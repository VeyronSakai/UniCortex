using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;
using UniCortex.Core.Extensions;
using UniCortex.Mcp;

var builder = Host.CreateApplicationBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddConsole(options =>
{
    options.LogToStandardErrorThreshold = LogLevel.Trace;
});

builder.Services.AddUniCortexCore();

builder.Services
    .AddMcpServer(options => options.ServerInstructions = ServerInstructions.Create())
    .WithStdioServerTransport()
    .WithToolsFromAssembly()
    .WithListToolsHandler(UniCortex.Mcp.Tools.ExtensionTools.ListToolsAsync)
    .WithCallToolHandler(UniCortex.Mcp.Tools.ExtensionTools.CallToolAsync);

// After the SDK has collected the tools of this assembly into the options.
builder.Services.PostConfigure<McpServerOptions>(ToolSchemaCompactor.Compact);

await builder.Build().RunAsync();
