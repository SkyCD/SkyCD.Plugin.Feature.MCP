using System;

namespace SkyCD.Plugin.Feature.MCP.Exceptions;

internal sealed class McpListenerStoppedException(string? url)
    : Exception($"The MCP listener at '{url}' stopped unexpectedly.");
