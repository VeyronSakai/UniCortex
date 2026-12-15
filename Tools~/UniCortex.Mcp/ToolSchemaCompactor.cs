using ModelContextProtocol.Server;
using UniCortex.Core.Domains;

namespace UniCortex.Mcp;

internal static class ToolSchemaCompactor
{
    /// <summary>
    /// Shortens the input schema of every tool registered from this assembly (see
    /// <see cref="ToolInputSchema.Compact"/>). The tools still accept null for an optional parameter: the SDK does
    /// not check arguments against the schema.
    /// </summary>
    public static void Compact(McpServerOptions options)
    {
        if (options.ToolCollection is null)
        {
            return;
        }

        // foreach allocates an enumerator here, once at startup: the collection has no index, and its ToArray
        // and CopyTo would allocate an array in its place.
        foreach (var tool in options.ToolCollection)
        {
            tool.ProtocolTool.InputSchema = ToolInputSchema.Compact(tool.ProtocolTool.InputSchema);
        }
    }
}
