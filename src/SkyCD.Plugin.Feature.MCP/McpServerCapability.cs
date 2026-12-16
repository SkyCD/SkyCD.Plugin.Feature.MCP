using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Feature.MCP.Configuration;
using SkyCD.Plugin.Feature.MCP.Services;
using SkyCD.Plugin.Feature.MCP.Views;
using SkyCD.SDK.Capabilities;
using SkyCD.SDK.Capabilities.Cli;
using SkyCD.SDK.Capabilities.Configuration;
using SkyCD.SDK.Capabilities.Logging;
using SkyCD.SDK.Localization;
using SkyCD.SDK.Services;

namespace SkyCD.Plugin.Feature.MCP;

public sealed class McpServerCapability
    : IActivatablePluginCapability, IPluginConfigurationCapability, IPluginSettingsConsumer
{
    private readonly McpServerHost server;
    private readonly ICliCommandService commands;
    private readonly ITranslationService translations;
    private McpSettings settings = new(true, 8765, null);

    public McpServerCapability(ILogger logger, ICliCommandService commands, ITranslationService translations)
    {
        server = new McpServerHost(logger);
        this.commands = commands;
        this.translations = translations;
        translations.RegisterCatalog(new EmbeddedTranslationCatalog(typeof(McpServerCapability).Assembly,
            "SkyCD.Plugin.Feature.MCP.Translations."));
    }

    public IReadOnlyList<PluginConfigurationDescriptor> Configurations =>
        [new("server", translations.Get("window.options.title"), translations.Get("window.options.group"))];

    public void ApplySettings(IReadOnlyDictionary<string, string?> values)
        => Volatile.Write(ref settings, McpSettings.Read(values));

    public Task ActivateAsync(CancellationToken cancellationToken = default)
    {
        var current = Volatile.Read(ref settings);
        return current.Enabled
            ? server.ApplyConfigurationAsync(current.Port, current.ExposedTools, commands, cancellationToken)
            : Task.CompletedTask;
    }

    public Task DeactivateAsync(CancellationToken cancellationToken = default)
        => server.StopAsync(cancellationToken);

    public async Task<PluginConfigurationPage> CreatePageAsync(PluginConfigurationRequest request,
        CancellationToken cancellationToken = default)
    {
        var available = await commands.ListCommandsAsync(cancellationToken).ConfigureAwait(false);
        var draft = new McpOptionsDraft(McpSettings.Read(request.CurrentSettings), available, server.BaseUrl, translations.Get);
        return new PluginConfigurationPage(() => new McpOptionsView { DataContext = draft },
            _ => Task.FromResult(draft.Save()));
    }
}
