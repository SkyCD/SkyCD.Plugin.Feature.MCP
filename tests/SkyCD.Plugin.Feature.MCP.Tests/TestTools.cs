using SkyCD.SDK.Capabilities.Cli.Exceptions;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Cli;
using SkyCD.SDK.Services;

namespace SkyCD.Plugin.Feature.MCP.Tests;

internal sealed class TestTools : ICliCommandService
{
    public IReadOnlyList<CliCommandDescriptor> AvailableCommands =>
        [
            Describe("open", "file", "format"),
            Describe("convert", "format", "in", "in-format", "out", "overwrite"),
            Describe("plugins list"),
            Describe("fileformats list") with { OutputSchema = new JsonObject { ["type"] = "array" } }
        ];

    public Task<JsonNode?> ExecuteAsync(string commandPath,
        IReadOnlyDictionary<string, JsonNode?>? input = null, CancellationToken cancellationToken = default)
    {
        if (commandPath == "fileformats list")
        {
            return Task.FromResult<JsonNode?>(new JsonArray("ascd"));
        }

        if (commandPath == "plugins list")
        {
            return Task.FromResult<JsonNode?>(new JsonObject());
        }

        return Task.FromException<JsonNode?>(new CliCommandExecutionException(commandPath, 2, "/private/path",
            input?.ContainsKey("file") == true
                ? "The specified catalog file does not exist."
                : "Provide the required file argument.",
            jsonOutput: input?.ContainsKey("file") == true ? new JsonObject { ["error"] = "missing_file" } : null));
    }

    private static CliCommandDescriptor Describe(string command, params string[] arguments)
        => new(command, null,
            new JsonObject
            {
                ["type"] = "object",
                ["properties"] = new JsonObject(arguments.Select(argument =>
                    KeyValuePair.Create<string, JsonNode?>(argument, new JsonObject { ["type"] = "string" })))
            }, new JsonObject());
}
