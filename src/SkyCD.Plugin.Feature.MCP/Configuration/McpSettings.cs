using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;

namespace SkyCD.Plugin.Feature.MCP.Configuration;

internal sealed record McpSettings(bool Enabled, int Port, IReadOnlyCollection<string>? ExposedTools)
{
    public static McpSettings Read(IReadOnlyDictionary<string, string?> settings)
    {
        var enabled = !bool.TryParse(settings.GetValueOrDefault("enabled"), out var parsed) || parsed;
        var port = int.TryParse(settings.GetValueOrDefault("port"), CultureInfo.InvariantCulture, out var value)
            ? Math.Clamp(value, 1, 65535)
            : 8765;

        var serialized = settings.GetValueOrDefault("exposed_tools");
        string[]? tools = null;
        if (serialized is not null)
        {
            try { tools = JsonSerializer.Deserialize<string[]>(serialized); }
            catch (JsonException) { tools = []; }
        }

        return new McpSettings(enabled, port, tools);
    }

    public Dictionary<string, string?> Write() => new()
    {
        ["enabled"] = Enabled.ToString(),
        ["port"] = Port.ToString(CultureInfo.InvariantCulture),
        ["exposed_tools"] = ExposedTools is null ? null : JsonSerializer.Serialize(ExposedTools)
    };
}
