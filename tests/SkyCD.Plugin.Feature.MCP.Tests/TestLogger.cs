using SkyCD.SDK.Capabilities.Logging;

namespace SkyCD.Plugin.Feature.MCP.Tests;

internal sealed class TestLogger : ILogger
{
    public PluginLogLevel MinimumLevel => PluginLogLevel.None;

    public bool IsEnabled(PluginLogLevel level) => false;

    public void Log(PluginLogLevel level, string message) { }
}
