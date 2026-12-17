using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UnityEngine;

namespace UniCortex.Editor.Infrastructures
{
    internal sealed class HttpListenerServer : IHttpServer
    {
        /// <summary>
        /// Upper bound for letting the current request write its response (e.g. 503 after cancellation)
        /// before the listener is closed. The request usually finishes within milliseconds once cancelled;
        /// the timeout only keeps a stuck handler from blocking the domain reload forever. It is generous because
        /// clients resend a request whose response is lost, which could run it twice.
        /// </summary>
        private static readonly TimeSpan s_currentRequestTaskTimeout = TimeSpan.FromSeconds(10);

        /// <summary>
        /// The server listens on the IPv4 loopback address itself rather than on the name localhost, which resolves
        /// to both 127.0.0.1 and ::1: HttpListener binds only one of them, and a client that tries the other first
        /// would send the session's token to whatever process of another OS account listens there.
        /// </summary>
        internal static string GetUrl(int port)
        {
            return $"http://127.0.0.1:{port}";
        }

        private readonly IRequestRouter _router;
        private readonly int _port;
        private HttpListener _listener;
        private CancellationTokenSource _cts;

        private readonly object _gate = new();
        /// <summary>
        /// Completes when the handling of the current request (including writing its response) ends.
        /// The listen loop handles one request at a time, so there is at most one such task.
        /// Written by the listen loop and read by Stop() on the main thread, so it is guarded by _gate.
        /// </summary>
        private Task _currentRequestTask = Task.CompletedTask;

        public HttpListenerServer(IRequestRouter router, int port)
        {
            _router = router;
            _port = port;
        }

        public void Start()
        {
            if (_listener != null)
            {
                return;
            }

            _listener = new HttpListener();

            try
            {
                _listener.Prefixes.Add($"{GetUrl(_port)}/");
                _listener.Start();
            }
            catch
            {
                Debug.LogError($"[UniCortex] Failed to start listening on port {_port}");

                try
                {
                    _listener.Close();
                }
                catch
                {
                    Debug.LogError($"[UniCortex] Failed to close listener after failed start on port {_port}");
                }
                finally
                {
                    _listener = null;
                }

                throw;
            }

            _cts = new CancellationTokenSource();
            // Start on a thread-pool thread so that async continuations never post
            // back to UnitySynchronizationContext, which stops being pumped during
            // Play Mode + Pause. All handlers that need Unity main-thread APIs
            // dispatch via MainThreadDispatcher.
            Task.Run(() => ListenLoopAsync(_cts.Token)).ContinueWith(
                t => Debug.LogError($"[UniCortex] Listen loop failed: {t.Exception}"),
                TaskContinuationOptions.OnlyOnFaulted);

            Debug.Log($"[UniCortex] Server started on {GetUrl(_port)}/");
        }

        public void Stop()
        {
            if (_listener == null)
            {
                return;
            }

            _cts?.Cancel();

            // Closing the listener ends open responses as they are (an empty 200 or a dropped connection).
            // Wait for the cancelled request to finish writing its error response first.
            // Handlers resume on thread-pool threads, so they can finish while the main thread waits here;
            // a handler that still needs the main thread just runs into the timeout.
            WaitForCurrentRequestTask();

            try
            {
                _listener.Stop();
                _listener.Close();
            }
            catch
            {
                Debug.LogError($"[UniCortex] Failed to stop listener on port {_port}");
            }

            _listener = null;
            _cts = null;
        }

        private async Task ListenLoopAsync(CancellationToken token)
        {
            while (_listener is { IsListening: true } && !token.IsCancellationRequested)
            {
                try
                {
                    var httpContext = await _listener.GetContextAsync();

                    // 1. Before the handler starts, publish a not-yet-completed task as the current request task,
                    //    so that Stop() waits for it even if it is called while the handler is still running
                    //    synchronously. Publishing it after the handler would let Stop() see nothing to wait for.
                    var currentRequestTcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                    lock (_gate)
                    {
                        _currentRequestTask = currentRequestTcs.Task;
                    }

                    try
                    {
                        // Returns after the response (including a 503 on cancellation) has been written.
                        await HandleContextAsync(httpContext, token);
                    }
                    finally
                    {
                        // 2. The response has been written: complete the task so that Stop() can close the listener.
                        currentRequestTcs.TrySetResult(true);
                    }
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch (HttpListenerException)
                {
                    break;
                }
            }
        }

        private void WaitForCurrentRequestTask()
        {
            Task currentRequestTask;
            lock (_gate)
            {
                currentRequestTask = _currentRequestTask;
            }

            if (!currentRequestTask.Wait(s_currentRequestTaskTimeout))
            {
                Debug.LogWarning("[UniCortex] Timed out waiting for the current request to respond before stopping.");
            }
        }

        /// <summary>
        /// Never throws: an exception that left this method would end the listen loop, and the server would answer
        /// no request until the next domain reload. Any sender can reach this code, without the token.
        /// </summary>
        private async Task HandleContextAsync(HttpListenerContext httpContext, CancellationToken token)
        {
            try
            {
                if (!HttpListenerRequestContext.TryParseMethod(httpContext.Request.HttpMethod, out var method))
                {
                    RespondMethodNotAllowed(httpContext);
                    return;
                }

                await HandleRequestAsync(new HttpListenerRequestContext(httpContext, method), httpContext, token);
            }
            catch (Exception e)
            {
                Debug.LogError($"[UniCortex] Request handling failed: {e}");
                AbortResponse(httpContext);
            }
        }

        /// <summary>
        /// Answers 405 to a method other than GET and POST, e.g. the OPTIONS of a browser's CORS preflight. The
        /// response has no body and is not logged: the sender has not shown that it knows the token, so it must not
        /// be able to fill the Console.
        /// </summary>
        private static void RespondMethodNotAllowed(HttpListenerContext httpContext)
        {
            try
            {
                var response = httpContext.Response;
                response.StatusCode = HttpStatusCodes.MethodNotAllowed;
                response.Headers["Allow"] = "GET, POST";
                // The request may have a body, which is not read (see HttpListenerRequestContext).
                response.KeepAlive = false;
                response.Close();
            }
            catch (Exception)
            {
                // The sender closed the connection.
                AbortResponse(httpContext);
            }
        }

        private static void AbortResponse(HttpListenerContext httpContext)
        {
            try
            {
                httpContext.Response.Abort();
            }
            catch (Exception)
            {
                // The connection is already closed.
            }
        }

        private async Task HandleRequestAsync(HttpListenerRequestContext context, HttpListenerContext httpContext,
            CancellationToken token)
        {
            try
            {
                await _router.HandleRequestAsync(context, token);
            }
            catch (OperationCanceledException e)
            {
                Debug.LogWarning(
                    $"[UniCortex] {httpContext.Request.HttpMethod} {httpContext.Request.Url.AbsolutePath} request was cancelled: {e.Message}");
                await TryWriteExceptionResponseAsync(context, e);
            }
            catch (Exception e)
            {
                Debug.LogError($"[UniCortex] Request handling failed: {e}");
                await TryWriteExceptionResponseAsync(context, e);
            }
        }

        private static async Task TryWriteExceptionResponseAsync(IRequestContext context, Exception exception)
        {
            try
            {
                await RequestExceptionResponder.RespondAsync(context, exception);
            }
            catch (ObjectDisposedException)
            {
            }
            catch (HttpListenerException)
            {
            }
        }
    }
}
