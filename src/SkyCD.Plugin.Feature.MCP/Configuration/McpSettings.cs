using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using SkyCD.SDK.Database.Collections;
using System.Text.Json.Serialization;

namespace SkyCD.Plugin.Feature.MCP.Configuration;

internal sealed record McpSettings(bool Enabled, int Port, [property: JsonPropertyName("exposed_tools")] IReadOnlyCollection<string>? ExposedTools, [property: JsonPropertyName("show_status_icon")] bool ShowStatusIcon = true) : IModel<string>
{
    public McpSettings() : this(true, 8765, null) { }
    public string Id => "settings";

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

        var showStatusIcon = !bool.TryParse(settings.GetValueOrDefault("show_status_icon"), out var showIcon) || showIcon;
        return new McpSettings(enabled, port, tools, showStatusIcon);
    }

    public Dictionary<string, string?> Write() => new()
    {
        ["enabled"] = Enabled.ToString(),
        ["show_status_icon"] = ShowStatusIcon.ToString(),
        ["port"] = Port.ToString(CultureInfo.InvariantCulture),
        ["exposed_tools"] = ExposedTools is null ? null : JsonSerializer.Serialize(ExposedTools)
    };
}
