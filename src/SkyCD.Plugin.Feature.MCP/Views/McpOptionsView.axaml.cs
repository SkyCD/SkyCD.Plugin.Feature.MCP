using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Input.Platform;
using SkyCD.Plugin.Feature.MCP.Configuration;

namespace SkyCD.Plugin.Feature.MCP.Views;

public partial class McpOptionsView : UserControl
{
    public McpOptionsView() => InitializeComponent();

    private async void CopyUrl(object? sender, RoutedEventArgs args)
    {
        if (DataContext is McpOptionsDraft { ActiveUrl: { } url } &&
            TopLevel.GetTopLevel(this)?.Clipboard is { } clipboard)
        {
            await clipboard.SetTextAsync(url);
        }
    }
}
