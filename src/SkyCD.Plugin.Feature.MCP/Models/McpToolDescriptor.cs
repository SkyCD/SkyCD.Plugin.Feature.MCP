using System.Text.Json.Nodes;
using SkyCD.SDK.Capabilities.Cli;

namespace SkyCD.Plugin.Feature.MCP.Models;

internal sealed class McpToolDescriptor(CliCommandDescriptor command, string baseUrl)
{
    public string Name { get; } = GetName(command.CommandPath);
    public string Url { get; } = $"{baseUrl}/tools/{command.CommandPath.Replace(' ', '/')}";
    public string CommandPath => command.CommandPath;
    public JsonObject InputSchema => command.InputSchema;
    public JsonObject OutputSchema { get; } = command.OutputSchema["type"] is JsonValue type &&
        type.TryGetValue<string>(out var name) && name == "array"
        ? new JsonObject
        {
            ["type"] = "object",
            ["description"] = command.OutputSchema["description"]?.DeepClone(),
            ["properties"] = new JsonObject
            {
                ["success"] = new JsonObject { ["type"] = "boolean" },
                ["command"] = new JsonObject { ["type"] = "string", ["const"] = command.CommandPath },
                ["data"] = command.OutputSchema.DeepClone()
            }
        }
        : command.OutputSchema;
    public string? Description => command.Description;

    internal static string GetName(string commandPath) => $"skycd.{commandPath.Replace(' ', '.')}";
}
