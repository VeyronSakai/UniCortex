using ModelContextProtocol.Protocol;
using UniCortex.Core.Domains.Interfaces;

namespace UniCortex.Mcp.Tools;

/// <summary>
/// Runs the body of an MCP tool call and turns its result or exception into a <see cref="CallToolResult"/>.
/// </summary>
internal static class McpToolExecution
{
    /// <summary>
    /// Runs the operation after every earlier tool call queued on the sequencer has finished, and returns an
    /// exception thrown by the operation as an error result instead of throwing it.
    /// Whole MCP tool calls are serialized here rather than relying only on Unity-side HTTP request ordering:
    /// a single tool call can span multiple HTTP requests (wait-for-server, polling, follow-up fetches), so
    /// request-level FIFO inside Unity does not guarantee FIFO completion order between tool calls.
    /// </summary>
    internal static ValueTask<CallToolResult> ExecuteAsync(
        IAsyncOperationSequencer sequencer,
        Func<CancellationToken, ValueTask<CallToolResult>> operation,
        CancellationToken cancellationToken = default)
    {
        return sequencer.EnqueueAsync(async ct =>
        {
            try
            {
                return await operation(ct);
            }
            catch (Exception ex)
            {
                return ToolErrorHandling.CreateErrorResult(ex);
            }
        }, cancellationToken);
    }

    /// <summary>
    /// Same as <see cref="ExecuteAsync"/>, returning the operation's string as a single text block.
    /// </summary>
    internal static ValueTask<CallToolResult> ExecuteTextAsync(
        IAsyncOperationSequencer sequencer,
        Func<CancellationToken, ValueTask<string>> operation,
        CancellationToken cancellationToken = default)
    {
        return ExecuteAsync(sequencer, async ct => CreateTextResult(await operation(ct)), cancellationToken);
    }

    /// <summary>
    /// Same as <see cref="ExecuteTextAsync"/>, but runs at once instead of queuing on the sequencer. For tools that
    /// do not talk to the Unity Editor's HTTP server, so they must not wait behind tool calls that the blocked
    /// Editor does not answer.
    /// </summary>
    internal static async ValueTask<CallToolResult> ExecuteTextWithoutSequencingAsync(
        Func<CancellationToken, ValueTask<string>> operation,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return CreateTextResult(await operation(cancellationToken));
        }
        catch (Exception ex)
        {
            return ToolErrorHandling.CreateErrorResult(ex);
        }
    }

    internal static CallToolResult CreateTextResult(string text)
    {
        return new CallToolResult { Content = [new TextContentBlock { Text = text }] };
    }
}
 