using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Mcp;

namespace SkyCD.Plugin.Feature.MCP.Tests;

internal sealed class TestTools : IMcpToolProvider
{
    public Task<IReadOnlyList<CliMcpToolDescriptor>> ListToolsAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<CliMcpToolDescriptor>>(
        [
            Describe("open", "file", "format"),
            Describe("convert", "format", "in", "in-format", "out", "overwrite"),
            Describe("plugins list")
        ]);

    public Task<CliMcpToolExecutionResult> InvokeToolAsync(string toolName,
        IReadOnlyDictionary<string, JsonNode?>? input = null, CancellationToken cancellationToken = default)
    {
        if (toolName == "skycd.plugins.list")
        {
            return Task.FromResult(new CliMcpToolExecutionResult(true, 0, new JsonObject(), null));
        }

        return Task.FromResult(new CliMcpToolExecutionResult(false, 2, null, "/private/path")
        {
            ClientError = input?.ContainsKey("file") == true
                ? "The specified catalog file does not exist."
                : "Provide the required file argument."
        });
    }

    private static CliMcpToolDescriptor Describe(string command, params string[] arguments)
        => new($"skycd.{command.Replace(' ', '.')}", $"/mcp/tools/{command.Replace(' ', '/')}", command,
            new JsonObject
            {
                ["type"] = "object",
                ["properties"] = new JsonObject(arguments.Select(argument =>
                    KeyValuePair.Create<string, JsonNode?>(argument, new JsonObject { ["type"] = "string" })))
            }, new JsonObject());
}
