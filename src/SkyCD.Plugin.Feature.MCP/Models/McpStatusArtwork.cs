using System;
using System.IO;

namespace SkyCD.Plugin.Feature.MCP.Models;

internal static class McpStatusArtwork
{
    // The MCP mark uses the geometry from the existing SkyCD status icon.
    public static byte[] Running { get; } = Load("mcp-running.png");
    public static byte[] Stopped { get; } = Load("mcp-stopped.png");

    private static byte[] Load(string name)
    {
        using var stream = typeof(McpStatusArtwork).Assembly.GetManifestResourceStream(
            $"SkyCD.Plugin.Feature.MCP.Assets.{name}") ?? throw new InvalidOperationException($"Missing artwork '{name}'.");
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return buffer.ToArray();
    }
}
