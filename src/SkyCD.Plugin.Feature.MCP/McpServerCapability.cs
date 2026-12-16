using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Feature.MCP.Services;
using SkyCD.SDK.Capabilities.Logging;
using SkyCD.SDK.Capabilities.Mcp;

namespace SkyCD.Plugin.Feature.MCP;

public sealed class McpServerCapability(ILogger logger) : IMcpServerCapability
{
    private readonly McpServerHost server = new(logger);

    public string? BaseUrl => server.BaseUrl;

    public Task ApplyConfigurationAsync(int port, IReadOnlyCollection<string>? exposedTools, IMcpToolProvider tools,
        CancellationToken cancellationToken = default)
        => server.ApplyConfigurationAsync(port, exposedTools, tools, cancellationToken);

    public Task StopAsync(CancellationToken cancellationToken = default) => server.StopAsync(cancellationToken);
}
