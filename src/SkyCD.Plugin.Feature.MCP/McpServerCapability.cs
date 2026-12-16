using System.Collections.Generic;
using SkyCD.Plugin.Feature.MCP.Models;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Feature.MCP.Configuration;
using SkyCD.Plugin.Feature.MCP.Services;
using SkyCD.Plugin.Feature.MCP.Views;
using SkyCD.SDK.Capabilities;
using SkyCD.SDK.Capabilities.Configuration;
using SkyCD.SDK.Capabilities.Ui;
using SkyCD.SDK.Localization;
using SkyCD.SDK.Services;

namespace SkyCD.Plugin.Feature.MCP;

public sealed class McpServerCapability
    : IPluginConfigurationCapability, IPluginSettingsConsumer, IStatusBarContribution
{
    private readonly StatusBarIcon statusIcon = new();
    private readonly McpListenerTask server;
    private readonly ICliCommandService commands;
    private readonly ITranslationService translations;
    private McpSettings settings = new(true, 8765, null);

    public McpServerCapability(McpListenerTask server, ICliCommandService commands, ITranslationService translations)
    {
        this.server = server;
        this.commands = commands;
        this.translations = translations;
        translations.RegisterCatalog(new EmbeddedTranslationCatalog(typeof(McpServerCapability).Assembly,
            "SkyCD.Plugin.Feature.MCP.Translations."));
        Icons = [statusIcon];
        server.StatusChanged += RefreshStatusIcon;
        RefreshStatusIcon();
    }

    public IReadOnlyList<StatusBarIcon> Icons { get; }

    public IReadOnlyList<PluginConfigurationDescriptor> Configurations =>
        [
            new("server", translations.Get("window.options.title"), translations.Get("window.options.group")),
            new("tools", translations.Get("window.options.exposed_tools"), translations.Get("window.options.group"), 1)
        ];

    public void ApplySettings(IReadOnlyDictionary<string, string?> values)
    {
        var updated = McpSettings.Read(values);
        Volatile.Write(ref settings, updated);
        server.UpdateSettings(updated);
        RefreshStatusIcon();
    }

    private void RefreshStatusIcon()
    {
        var url = server.BaseUrl;
        statusIcon.Icon = url is null ? McpStatusArtwork.Stopped : McpStatusArtwork.Running;
        statusIcon.Tooltip = url is null
            ? translations.Get("window.options.stopped")
            : translations.Format("window.options.running", url);
        statusIcon.IsVisible = Volatile.Read(ref settings).ShowStatusIcon;
    }

    public Task<PluginConfigurationPage> CreatePageAsync(PluginConfigurationRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var isToolsPage = request.ConfigurationId == "tools";
        var available = isToolsPage ? commands.AvailableCommands : [];
        var draft = new McpOptionsDraft(McpSettings.Read(request.CurrentSettings), available, server.BaseUrl,
            translations.Get, translations.Format);
        return Task.FromResult(new PluginConfigurationPage(() => isToolsPage
                ? new McpToolsView { DataContext = draft }
                : new McpOptionsView { DataContext = draft },
            _ => Task.FromResult(SavePage(request.CurrentSettings, draft, isToolsPage))));
    }

    private static PluginConfigurationResult SavePage(IReadOnlyDictionary<string, string?> original,
        McpOptionsDraft draft, bool isToolsPage)
    {
        var result = draft.Save();
        if (!result.Success)
        {
            return result;
        }

        string[] keys = isToolsPage ? ["exposed_tools"] : ["enabled", "port", "show_status_icon"];
        var settings = new Dictionary<string, string?>(original, System.StringComparer.OrdinalIgnoreCase);
        foreach (var key in keys)
        {
            settings[key] = result.Settings[key];
        }

        return new PluginConfigurationResult { Success = true, Settings = settings };
    }
}
