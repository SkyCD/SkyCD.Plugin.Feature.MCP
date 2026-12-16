using System.Text.Json.Nodes;
using SkyCD.SDK.Capabilities.Cli;

namespace SkyCD.Plugin.Feature.MCP.Models;

internal sealed class McpToolDescriptor(CliCommandDescriptor command, string baseUrl)
{
    public string Name { get; } = GetName(command.CommandPath);
    public string Url { get; } = $"{baseUrl}/tools/{command.CommandPath.Replace(' ', '/')}";
    public string CommandPath => command.CommandPath;
    public JsonObject InputSchema => command.InputSchema;
    public JsonObject OutputSchema => command.OutputSchema;
    public string? Description => command.Description;

    internal static string GetName(string commandPath) => $"skycd.{commandPath.Replace(' ', '.')}";
}
