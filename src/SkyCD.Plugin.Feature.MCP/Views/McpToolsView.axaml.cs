using Avalonia.Controls;
using Avalonia.Interactivity;
using SkyCD.Plugin.Feature.MCP.Configuration;

namespace SkyCD.Plugin.Feature.MCP.Views;

public partial class McpToolsView : UserControl
{
    public McpToolsView() => InitializeComponent();

    private void SelectAll(object? sender, RoutedEventArgs args) => (DataContext as McpOptionsDraft)?.SetAll(true);

    private void ClearAll(object? sender, RoutedEventArgs args) => (DataContext as McpOptionsDraft)?.SetAll(false);
}
