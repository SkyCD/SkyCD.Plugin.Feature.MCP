using System;
using Microsoft.Extensions.Logging;

namespace SkyCD.Plugin.Feature.MCP.Tests;

internal sealed class TestLogger : ILogger
{
    public bool IsEnabled(LogLevel level) => false;

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public void Log<TState>(LogLevel level, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
    }
}
