using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Feature.MCP.Services;

namespace SkyCD.Plugin.Feature.MCP.Tests;

internal sealed class TestServer : IDisposable
{
    private readonly McpServerHost capability = new(new TestLogger());
    private readonly TestTools tools = new();
    private int port;
    private bool enabled;
    private IReadOnlyCollection<string>? exposedTools;

    public string? BaseUrl => capability.BaseUrl;
    public bool IsRunning => BaseUrl is not null;

    public void UpdateConfiguration(bool enabled, int port, IReadOnlyCollection<string>? exposedTools = null)
    {
        this.enabled = enabled;
        this.port = port;
        this.exposedTools = exposedTools;
    }

    public Task ApplyConfigurationAsync() => enabled
        ? capability.ApplyConfigurationAsync(port, exposedTools, tools, CancellationToken.None)
        : capability.StopAsync(CancellationToken.None);

    public void Dispose() => capability.StopAsync(CancellationToken.None).GetAwaiter().GetResult();
}
