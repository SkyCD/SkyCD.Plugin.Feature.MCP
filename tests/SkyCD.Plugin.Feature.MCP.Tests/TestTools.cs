using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Cli;

namespace SkyCD.Plugin.Feature.MCP.Tests;

internal sealed class TestTools : ICliCommandService
{
    public Task<IReadOnlyList<CliCommandDescriptor>> ListCommandsAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<CliCommandDescriptor>>(
        [
            Describe("open", "file", "format"),
            Describe("convert", "format", "in", "in-format", "out", "overwrite"),
            Describe("plugins list")
        ]);

    public Task<CliCommandResult> ExecuteAsync(string commandPath,
        IReadOnlyDictionary<string, JsonNode?>? input = null, CancellationToken cancellationToken = default)
    {
        if (commandPath == "plugins list")
        {
            return Task.FromResult(new CliCommandResult(true, 0, new JsonObject(), null));
        }

        return Task.FromResult(new CliCommandResult(false, 2, null, "/private/path")
        {
            ClientError = input?.ContainsKey("file") == true
                ? "The specified catalog file does not exist."
                : "Provide the required file argument."
        });
    }

    private static CliCommandDescriptor Describe(string command, params string[] arguments)
        => new(command,
            new JsonObject
            {
                ["type"] = "object",
                ["properties"] = new JsonObject(arguments.Select(argument =>
                    KeyValuePair.Create<string, JsonNode?>(argument, new JsonObject { ["type"] = "string" })))
            }, new JsonObject());
}
