namespace UniCortex.Core.Domains.Interfaces;

public interface IUnityEditorClient
{
    /// <summary>
    /// Sends GET /ping and returns once the server answers. The HTTP pipeline resends the request until the server
    /// answers (e.g. while the domain reloads), so this returns only when the Editor is ready.
    /// </summary>
    ValueTask WaitForServerAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Waits for the server, then POSTs the request (when not null) as JSON and returns the response deserialized
    /// as <typeparamref name="TRes"/>. Throws <see cref="HttpRequestException"/> with the Editor's error message
    /// when the Editor answers with an error status.
    /// </summary>
    ValueTask<TRes> PostAsync<TReq, TRes>(string route, TReq? request = null,
        CancellationToken cancellationToken = default) where TReq : class;

    /// <summary>
    /// Waits for the server, then GETs the route with the non-null fields of the request as query parameters and
    /// returns the response deserialized as <typeparamref name="TRes"/>. Throws <see cref="HttpRequestException"/>
    /// with the Editor's error message when the Editor answers with an error status.
    /// </summary>
    ValueTask<TRes> GetAsync<TReq, TRes>(string route, TReq? request = null,
        CancellationToken cancellationToken = default) where TReq : class;
}
