using System;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Feature.MCP.Configuration;
using SkyCD.Plugin.Feature.MCP.Exceptions;
using Microsoft.Extensions.Logging;
using SkyCD.SDK.Plugins;
using SkyCD.SDK.Console;

namespace SkyCD.Plugin.Feature.MCP.Services;

public sealed class McpListenerTask(ILogger logger, IConsoleCommandService commands) : IBackgroundTask
{
    private readonly McpServerHost server = new(logger);
    private McpSettings settings = new(true, 8765, null);

    public int RescheduleInterval => 0;

    internal string? BaseUrl => server.BaseUrl;

    internal event Action? StatusChanged
    {
        add => server.StatusChanged += value;
        remove => server.StatusChanged -= value;
    }

    internal void UpdateSettings(McpSettings value) => Volatile.Write(ref settings, value);

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var current = Volatile.Read(ref settings);
        if (!current.Enabled)
        {
            return;
        }

        try
        {
            await server.ApplyConfigurationAsync(current.Port, current.ExposedTools, commands, cancellationToken,
                propagateFailure: true).ConfigureAwait(false);
            var url = server.BaseUrl;
            await server.Completion.WaitAsync(cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            throw new McpListenerStoppedException(url);
        }
        finally
        {
            await server.StopAsync(CancellationToken.None).ConfigureAwait(false);
        }
    }
}
