using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using SkyCD.SDK.Capabilities.Logging;
using SkyCD.SDK.Capabilities.Cli;
using SkyCD.SDK.Services;
using SkyCD.Plugin.Feature.MCP.Models;

namespace SkyCD.Plugin.Feature.MCP.Services;

internal sealed class McpServerHost(ILogger logger)
{
    private static readonly TimeSpan ShutdownTimeout = TimeSpan.FromSeconds(3);
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly Lock sync = new();
    private WebApplication? webApp;
    private Task? webAppTask;
    private string? baseUrl;
    private IReadOnlySet<string>? appliedExposedTools;

    public event Action? StatusChanged;

    public string? BaseUrl
    {
        get
        {
            lock (sync)
            {
                return webAppTask is { IsCompleted: false } &&
                       webApp?.Lifetime.ApplicationStopping.IsCancellationRequested == false
                    ? baseUrl
                    : null;
            }
        }
    }

    public async Task ApplyConfigurationAsync(int port, IReadOnlyCollection<string>? exposedTools,
        ICliCommandService tools, CancellationToken cancellationToken)
    {
        port = Math.Clamp(port, 1, 65535);
        var exposed = exposedTools is null ? null : new HashSet<string>(exposedTools, StringComparer.OrdinalIgnoreCase);
        var desiredBaseUrl = $"http://127.0.0.1:{port}/mcp";

        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            lock (sync)
            {
                // The MCP tool list is fixed at startup, so a changed exposure selection needs a restart.
                if (webAppTask is { IsCompleted: false } &&
                    string.Equals(baseUrl, desiredBaseUrl, StringComparison.Ordinal) &&
                    SetsEqual(exposed, appliedExposedTools))
                {
                    return;
                }
            }

            await StopInternalAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                await StartInternalAsync(port, desiredBaseUrl, exposed, tools, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                logger.Log(PluginLogLevel.Error, $"Failed to start the MCP server on port {port}: {exception.Message}");
                await StopInternalAsync(cancellationToken).ConfigureAwait(false);
            }
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await StopInternalAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task StartInternalAsync(int port, string desiredBaseUrl, IReadOnlySet<string>? exposed,
        ICliCommandService bridge, CancellationToken cancellationToken)
    {
        var rootUrl = $"http://127.0.0.1:{port}";
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseSetting(WebHostDefaults.ServerUrlsKey, rootUrl);

        cancellationToken.ThrowIfCancellationRequested();
        var commands = bridge.AvailableCommands;
        var descriptors = commands.Select(command => new McpToolDescriptor(command, desiredBaseUrl));
        // Disabled tools must be neither advertised nor invokable, so the legacy endpoints share this list.
        var exposedDescriptors = FilterExposedTools(descriptors, exposed);
        var serverTools = exposedDescriptors.Select(descriptor => CreateTool(bridge, descriptor))
            .ToArray();

        builder.Services.AddMcpServer()
            .WithHttpTransport(options =>
            {
                options.Stateless = false;
#pragma warning disable MCP9004
                options.EnableLegacySse = true;
#pragma warning restore MCP9004
            })
            .WithTools(serverTools);

        var app = builder.Build();
        try
        {
            app.MapMcp("/mcp");

            // Keep legacy helper endpoints for manual diagnostics and backwards compatibility.
            app.MapGet("/mcp/tools", () => Results.Json(new { tools = exposedDescriptors }, JsonOptions));
            app.MapMethods("/mcp/tools/{**toolPath}", ["GET", "POST"], async (HttpContext context,
                string? toolPath, CancellationToken toolCancellationToken) =>
            {
                if (string.IsNullOrWhiteSpace(toolPath))
                {
                    return Results.BadRequest(new { error = "Tool path is required." });
                }

                var toolName = $"skycd.{toolPath.Replace('/', '.')}";
                if (exposed is not null && !exposed.Contains(toolName))
                {
                    return Results.Json(new { error = $"Tool '{toolName}' is not exposed." },
                        statusCode: StatusCodes.Status403Forbidden);
                }

                JsonObject? payload = null;
                if (HttpMethods.IsPost(context.Request.Method))
                {
                    payload = await JsonSerializer.DeserializeAsync<JsonObject>(context.Request.Body,
                        cancellationToken: toolCancellationToken);
                }

                IReadOnlyDictionary<string, JsonNode?>? input = null;
                if (payload?["input"] is JsonObject inputObject)
                {
                    var map = new Dictionary<string, JsonNode?>(StringComparer.OrdinalIgnoreCase);
                    foreach (var item in inputObject)
                    {
                        map[item.Key] = item.Value;
                    }

                    input = map;
                }

                var commandPath = toolPath.Replace('/', ' ');
                try
                {
                    var output = await bridge.ExecuteAsync(commandPath, input, toolCancellationToken);
                    return Results.Json(new
                    {
                        success = true,
                        exitCode = 0,
                        data = ToToolOutput(commandPath, output),
                        error = (string?)null
                    }, JsonOptions);
                }
                catch (CliCommandExecutionException exception)
                {
                    return Results.BadRequest(new
                    {
                        success = false,
                        exitCode = exception.ExitCode,
                        data = exception.JsonOutput,
                        error = exception.Diagnostic
                    });
                }
            });

            await app.StartAsync(cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            await DisposeApplicationAsync(app).ConfigureAwait(false);
            throw;
        }

        lock (sync)
        {
            webApp = app;
            baseUrl = desiredBaseUrl;
            appliedExposedTools = exposed;
            webAppTask = WaitForShutdownAsync(app, desiredBaseUrl);
        }

        app.Lifetime.ApplicationStopping.Register(() => StatusChanged?.Invoke());
        StatusChanged?.Invoke();
    }

    /// <summary>Keeps only the descriptors the exposure selection allows; a <c>null</c> selection exposes all.</summary>
    internal static IReadOnlyList<McpToolDescriptor> FilterExposedTools(IEnumerable<McpToolDescriptor> descriptors,
        IReadOnlySet<string>? exposed)
    {
        return descriptors.Where(descriptor => exposed is null || exposed.Contains(descriptor.Name)).ToArray();
    }

    private static bool SetsEqual(IReadOnlySet<string>? first, IReadOnlySet<string>? second)
    {
        if (first is null || second is null)
        {
            return first is null && second is null;
        }

        return first.SetEquals(second);
    }

    private async Task StopInternalAsync(CancellationToken cancellationToken)
    {
        WebApplication? app;
        Task? running;
        lock (sync)
        {
            app = webApp;
            running = webAppTask;
            webApp = null;
            webAppTask = null;
            baseUrl = null;
            appliedExposedTools = null;
        }

        if (app is null)
        {
            return;
        }

        StatusChanged?.Invoke();
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(ShutdownTimeout);

        try
        {
            await app.StopAsync(cts.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            logger.Log(PluginLogLevel.Warning, $"The MCP server did not stop within {ShutdownTimeout}.");
        }
        catch (Exception exception)
        {
            logger.Log(PluginLogLevel.Error, $"The MCP server failed to stop cleanly. {exception.Message}");
        }

        await DisposeApplicationAsync(app, cts.Token).ConfigureAwait(false);

        if (running is not null)
        {
            try
            {
                await running.WaitAsync(ShutdownTimeout).ConfigureAwait(false);
            }
            catch (TimeoutException)
            {
                ObserveFailure(running);
                logger.Log(PluginLogLevel.Debug, $"The MCP server shutdown task did not complete within {ShutdownTimeout}.");
            }
            catch (Exception exception)
            {
                logger.Log(PluginLogLevel.Debug, $"The MCP server shutdown task faulted. {exception.Message}");
            }
        }
    }

    private async Task DisposeApplicationAsync(WebApplication app, CancellationToken cancellationToken = default)
    {
        var disposeTask = app.DisposeAsync().AsTask();
        try
        {
            if (cancellationToken.CanBeCanceled)
            {
                await disposeTask.WaitAsync(ShutdownTimeout, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                await disposeTask.WaitAsync(ShutdownTimeout).ConfigureAwait(false);
            }
        }
        catch (TimeoutException)
        {
            ObserveFailure(disposeTask);
            logger.Log(PluginLogLevel.Warning, $"Disposing the MCP server timed out after {ShutdownTimeout}.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            ObserveFailure(disposeTask);
            logger.Log(PluginLogLevel.Warning, $"Disposing the MCP server was cancelled after {ShutdownTimeout}.");
        }
        catch (Exception exception)
        {
            logger.Log(PluginLogLevel.Error, $"The MCP server failed to dispose cleanly. {exception.Message}");
        }
    }

    private static void ObserveFailure(Task task) =>
        _ = task.ContinueWith(
            static completed => _ = completed.Exception,
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);

    private async Task WaitForShutdownAsync(WebApplication app, string desiredBaseUrl)
    {
        try
        {
            await app.WaitForShutdownAsync().ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            logger.Log(PluginLogLevel.Error, $"The MCP server at {desiredBaseUrl} stopped unexpectedly: {exception.Message}");
        }
    }

    private static McpServerTool CreateTool(ICliCommandService bridge, McpToolDescriptor descriptor)
    {
        Func<RequestContext<CallToolRequestParams>, CancellationToken, Task<object?>> del =
            (request, cancellationToken) => InvokeBridgeToolAsync(bridge, descriptor.CommandPath, request, cancellationToken);

        var tool = McpServerTool.Create(del, new McpServerToolCreateOptions
        {
            Name = descriptor.Name,
            Description = descriptor.CommandPath,
            ReadOnly = false
        });
        tool.ProtocolTool.InputSchema = JsonSerializer.SerializeToElement(descriptor.InputSchema, JsonOptions);
        return tool;
    }

    private static async Task<object?> InvokeBridgeToolAsync(ICliCommandService bridge, string commandPath,
        RequestContext<CallToolRequestParams> request, CancellationToken cancellationToken)
    {
        var arguments = request.Params?.Arguments;
        IReadOnlyDictionary<string, JsonNode?>? input = null;
        if (arguments is not null)
        {
            var map = new Dictionary<string, JsonNode?>(StringComparer.OrdinalIgnoreCase);
            foreach (var argument in arguments)
            {
                map[argument.Key] = JsonSerializer.SerializeToNode(argument.Value, JsonOptions);
            }

            input = map;
        }

        try
        {
            var output = await bridge.ExecuteAsync(commandPath, input, cancellationToken);
            return ToToolOutput(commandPath, output);
        }
        catch (CliCommandExecutionException exception) when (exception.ClientMessage is not null)
        {
            throw new McpException(exception.ClientMessage);
        }
    }

    private static JsonObject ToToolOutput(string commandPath, JsonNode? output)
    {
        if (output is JsonObject payload)
        {
            return payload;
        }

        var result = new JsonObject { ["success"] = true, ["command"] = commandPath };
        if (output is not null)
        {
            result["data"] = output;
        }

        return result;
    }
}
