using System;
using System.Threading;
using System.Threading.Tasks;
using UniCortex.Editor.Domains.Interfaces;
using UniCortex.Editor.Domains.Models;
using UniCortex.Editor.UseCases;
using UnityEngine;

namespace UniCortex.Editor.Handlers.Profiler
{
    internal sealed class SetProfilerSettingsHandler
    {
        private readonly SetProfilerSettingsUseCase _useCase;

        public SetProfilerSettingsHandler(SetProfilerSettingsUseCase useCase)
        {
            _useCase = useCase;
        }

        /// <summary>
        /// Registers POST /profiler/settings.
        /// </summary>
        public void Register(IRequestRouter router)
        {
            router.Register(HttpMethodType.Post, ApiRoutes.ProfilerSettings, HandleAsync);
        }

        /// <summary>
        /// JsonUtility does not support Nullable&lt;T&gt; and leaves no trace of an omitted array, so the body is
        /// read into this class and whether each field was given is told from the body text.
        /// </summary>
        [Serializable]
        private class RawSetProfilerSettingsRequest
        {
            public bool deepProfiling;
            public string[] callStacks;
            public string[] activateModules;
            public string[] deactivateModules;
        }

        private async Task HandleAsync(IRequestContext context, CancellationToken cancellationToken)
        {
            var body = await context.ReadBodyAsync() ?? "";
            var raw = string.IsNullOrEmpty(body)
                ? new RawSetProfilerSettingsRequest()
                : JsonUtility.FromJson<RawSetProfilerSettingsRequest>(body);
            var request = new SetProfilerSettingsRequest
            {
                deepProfiling = body.Contains("\"deepProfiling\"") ? raw.deepProfiling : (bool?)null,
                callStacks = body.Contains("\"callStacks\"") ? raw.callStacks ?? Array.Empty<string>() : null,
                activateModules = body.Contains("\"activateModules\"")
                    ? raw.activateModules ?? Array.Empty<string>()
                    : null,
                deactivateModules = body.Contains("\"deactivateModules\"")
                    ? raw.deactivateModules ?? Array.Empty<string>()
                    : null
            };

            try
            {
                // Nothing to change, and unknown names, throw ArgumentException, which the router answers with 400.
                var domainReloading = await _useCase.ExecuteAsync(request, cancellationToken);
                var json = JsonUtility.ToJson(new SetProfilerSettingsResponse { domainReloading = domainReloading });
                await context.WriteResponseAsync(HttpStatusCodes.Ok, json);
            }
            catch (InvalidOperationException ex)
            {
                // Deep Profile changed in Play Mode, or an unsupported Unity version.
                var errorJson = JsonUtility.ToJson(new ErrorResponse(ex.Message));
                await context.WriteResponseAsync(HttpStatusCodes.BadRequest, errorJson);
            }
        }
    }
}
