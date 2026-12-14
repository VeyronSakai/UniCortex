using ModelContextProtocol.Protocol;

namespace UniCortex.Mcp.Tools;

internal static class ToolErrorHandling
{
    /// <summary>
    /// Creates an error result whose text is the exception message, or "Unexpected error." when the message is
    /// empty.
    /// </summary>
    internal static CallToolResult CreateErrorResult(Exception ex)
    {
        var message = string.IsNullOrWhiteSpace(ex.Message) ? "Unexpected error." : ex.Message;
        return new CallToolResult
        {
            IsError = true,
            Content = [new TextContentBlock { Text = message }]
        };
    }
}
