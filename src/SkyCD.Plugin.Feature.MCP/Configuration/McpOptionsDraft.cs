using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using SkyCD.Plugin.Feature.MCP.Models;
using SkyCD.SDK.Capabilities.Cli;

namespace SkyCD.Plugin.Feature.MCP.Configuration;

internal sealed class McpOptionsDraft : INotifyPropertyChanged
{
    private readonly McpSettings original;
    private readonly IReadOnlyList<McpToolOption> options;
    private readonly Func<string, string> translate;
    private readonly Func<string, object[], string>? format;
    private bool? allSelection;
    private string search = string.Empty;

    public McpOptionsDraft(McpSettings settings, IReadOnlyList<CliCommandDescriptor> commands, string? activeUrl,
        Func<string, string> translate, Func<string, object[], string>? format = null)
    {
        original = settings;
        this.translate = translate;
        this.format = format;
        Enabled = settings.Enabled;
        ShowStatusIcon = settings.ShowStatusIcon;
        Port = settings.Port;
        ActiveUrl = activeUrl;
        var exposed = settings.ExposedTools?.ToHashSet(StringComparer.OrdinalIgnoreCase);
        options = commands.Select(command => new McpToolOption(McpToolDescriptor.GetName(command.CommandPath),
                command.Description, exposed is null || exposed.Contains(McpToolDescriptor.GetName(command.CommandPath))))
            .OrderBy(option => option.Name, StringComparer.OrdinalIgnoreCase).ToArray();
        foreach (var option in options)
        {
            option.PropertyChanged += (_, _) => Notify(nameof(ExposedSummary));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public string EnableLabel => translate("window.options.enable");
    public string PortLabel => translate("window.options.port");
    public string ServerUrlLabel => translate("window.options.server_url");
    public string CopyUrlLabel => translate("window.options.copy_url");
    public string StoppedLabel => translate("window.options.stopped");
    public string NameLabel => translate("column.options.tool_name");
    public string DescriptionLabel => translate("column.options.tool_description");
    public string NoMatchingToolsLabel => translate("window.options.no_matching_tools");
    public string ExposedSummary => format?.Invoke("window.options.exposed_summary",
        [options.Count(option => option.IsExposed), options.Count]) ?? string.Empty;
    public bool ShowNoMatchingTools => !VisibleTools.Any();
    public string SearchToolsLabel => translate("window.options.search_tools");
    public string SelectAllLabel => translate("window.options.select_all");
    public string ClearAllLabel => translate("window.options.clear_all");
    public string ShowStatusIconLabel => translate("window.options.show_status_icon");
    public bool Enabled { get; set; }
    public bool ShowStatusIcon { get; set; }
    public int? Port { get; set; }
    public string? ActiveUrl { get; }
    public bool IsRunning => ActiveUrl is not null;
    public bool IsStopped => !IsRunning;
    public string Search
    {
        get => search;
        set
        {
            search = value ?? string.Empty;
            Notify(nameof(VisibleTools));
            Notify(nameof(ShowNoMatchingTools));
        }
    }

    public IEnumerable<McpToolOption> VisibleTools => options.Where(option =>
        option.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
        option.Description?.Contains(search, StringComparison.OrdinalIgnoreCase) == true);

    public void SetAll(bool enabled)
    {
        allSelection = enabled;
        foreach (var option in options)
        {
            option.IsExposed = enabled;
        }
    }

    private void Notify(string property) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));

    public bool IsServerChanged => Enabled != original.Enabled || Port != original.Port || ShowStatusIcon != original.ShowStatusIcon;
    public bool IsToolsChanged => !string.Equals(OriginalTools, SerializedTools, StringComparison.Ordinal);
    private string? OriginalTools => original.Write()["exposed_tools"];
    private string? SerializedTools => BuildSettings()?.Write()["exposed_tools"];
    public string? ValidationError => Port is not (>= 1 and <= 65535) ? translate("message.options.invalid_port") : null;

    public McpSettings? BuildSettings()
    {
        if (Port is not (>= 1 and <= 65535)) return null;
        var selected = options.Where(option => option.IsExposed).Select(option => option.Name);
        var exposeFuture = (allSelection ?? (original.ExposedTools is null)) && options.All(option => option.IsExposed);
        var unavailable = allSelection is null
            ? original.ExposedTools?.Except(options.Select(option => option.Name), StringComparer.OrdinalIgnoreCase) ?? []
            : [];
        var exposed = exposeFuture ? null : selected.Concat(unavailable).ToArray();
        return new McpSettings(Enabled, Port.Value, exposed, ShowStatusIcon);
    }
}
