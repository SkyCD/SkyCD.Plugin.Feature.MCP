using System.ComponentModel;

namespace SkyCD.Plugin.Feature.MCP.Models;

internal sealed class McpToolOption(string name, string? description, bool isExposed) : INotifyPropertyChanged
{
    private bool exposed = isExposed;
    public event PropertyChangedEventHandler? PropertyChanged;
    public string Name => name;
    public string? Description => description;

    public bool IsExposed
    {
        get => exposed;
        set
        {
            if (exposed == value) return;
            exposed = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsExposed)));
        }
    }
}
