using System;
using System.Collections.Generic;
using SkyCD.SDK.Database.PluginData;
using Avalonia.Controls;
using SkyCD.Plugin.Feature.MCP.Models;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Feature.MCP.Configuration;
using SkyCD.Plugin.Feature.MCP.Services;
using SkyCD.Plugin.Feature.MCP.Views;

using SkyCD.SDK.UI.Configuration;
using SkyCD.SDK.UI.StatusBar;
using SkyCD.SDK.Localization;
using SkyCD.SDK.Console;
using SkyCD.SDK.UI;

namespace SkyCD.Plugin.Feature.MCP;

public sealed class McpServerCapability
    : IPluginConfigurationCapability, IStatusBarContributionCapability, IDisposable
{
    private readonly StatusBarIcon statusIcon = new();
    private readonly McpListenerTask server;
    private readonly IConsoleCommandService commands;
    private readonly ITranslationService translations;
    private McpSettings settings = new();
    private readonly IPluginSettingsCollection<McpSettings, string> storedSettings;

    public McpServerCapability(McpListenerTask server, IConsoleCommandService commands, ITranslationService translations, IPluginDatabaseService database, IUserInterfaceService? userInterface = null)
    {
        this.server = server;
        this.commands = commands;
        this.translations = translations;
        translations.RegisterCatalog(new EmbeddedTranslationCatalog(typeof(McpServerCapability).Assembly,
            "SkyCD.Plugin.Feature.MCP.Translations."));
        Icons = [statusIcon];
        storedSettings = database.GetSettingsCollection<McpSettings, string>();
        ConfigurationPages = new Dictionary<string, IPluginConfigurationPage>
        {
            ["server"] = new OptionsPage(this, false, userInterface),
            ["tools"] = new OptionsPage(this, true, userInterface)
        };
        OnSettingsChanged(this, storedSettings.Get());
        storedSettings.Changed += OnSettingsChanged;
        server.StatusChanged += RefreshStatusIcon;
        RefreshStatusIcon();
    }

    public IReadOnlyList<StatusBarIcon> Icons { get; }

    public IReadOnlyDictionary<string, IPluginConfigurationPage> ConfigurationPages { get; }

    private void OnSettingsChanged(object? sender, McpSettings updated)
    {
        Volatile.Write(ref settings, updated);
        server.UpdateSettings(updated);
        RefreshStatusIcon();
    }

    public void Dispose()
    {
        storedSettings.Changed -= OnSettingsChanged;
        server.StatusChanged -= RefreshStatusIcon;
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

    private sealed class OptionsPage(McpServerCapability plugin, bool isToolsPage, IUserInterfaceService? userInterface) : IPluginConfigurationPage
    {
        public string Title => plugin.translations.Get(isToolsPage ? "window.options.exposed_tools" : "window.options.title");
        public string Group => plugin.translations.Get("window.options.group");
        public int Order => isToolsPage ? 1 : 0;
        public Task OpenAsync(CancellationToken cancellationToken = default) =>
            userInterface?.AvailableConfigurationPages.TryGetValue($"plugin:skycd.mcp/{(isToolsPage ? "tools" : "server")}", out var page) == true
                ? page.OpenAsync(cancellationToken) : Task.CompletedTask;
        public Task<IPluginConfigurationPageInstance> CreatePageAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var available = isToolsPage ? plugin.commands.AvailableCommands : [];
            var draft = new McpOptionsDraft(plugin.storedSettings.Get(), available, plugin.server.BaseUrl,
                plugin.translations.Get, plugin.translations.Format);
            return Task.FromResult<IPluginConfigurationPageInstance>(new Instance(plugin.storedSettings, draft, isToolsPage));
        }
    }

    private sealed class Instance(IPluginSettingsCollection<McpSettings, string> storage, McpOptionsDraft draft,
        bool isToolsPage) : IPluginConfigurationPageInstance
    {
        private Control? view;
        private McpSettings? saved;
        public object Content => view ??= isToolsPage ? new McpToolsView { DataContext = draft } : new McpOptionsView { DataContext = draft };
        public bool IsChanged => saved is null ? isToolsPage ? draft.IsToolsChanged : draft.IsServerChanged
            : isToolsPage ? saved.Write()["exposed_tools"] != draft.BuildSettings()?.Write()["exposed_tools"]
            : saved.Enabled != draft.Enabled || saved.Port != draft.Port || saved.ShowStatusIcon != draft.ShowStatusIcon;
        public Task<bool> ValidateAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var error = isToolsPage ? null : draft.ValidationError;
            if (view is McpOptionsView options && options.FindControl<NumericUpDown>("PortInput") is { } port)
                DataValidationErrors.SetErrors(port, error is null ? null : new[] { error });
            return Task.FromResult(error is null);
        }
        public Task CommitAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!IsChanged) return Task.CompletedTask;
            var updated = draft.BuildSettings() ?? throw new InvalidOperationException(draft.ValidationError);
            var current = storage.Get();
            storage.Save(isToolsPage ? current with { ExposedTools = updated.ExposedTools }
                : current with { Enabled = updated.Enabled, Port = updated.Port, ShowStatusIcon = updated.ShowStatusIcon });
            saved = updated;
            return Task.CompletedTask;
        }
    }
}
