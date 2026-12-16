using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using SkyCD.SDK.Services;

namespace SkyCD.Plugin.Feature.MCP.Views;

public partial class McpStatusView : UserControl
{
    public static readonly StyledProperty<bool> IsRunningProperty =
        AvaloniaProperty.Register<McpStatusView, bool>(nameof(IsRunning));

    public static readonly StyledProperty<string> StatusDescriptionProperty =
        AvaloniaProperty.Register<McpStatusView, string>(nameof(StatusDescription), string.Empty);

    public McpStatusView(Func<string?> getBaseUrl, ITranslationService translations)
    {
        InitializeComponent();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        timer.Tick += (_, _) => Refresh();
        AttachedToVisualTree += (_, _) =>
        {
            Refresh();
            timer.Start();
        };
        DetachedFromVisualTree += (_, _) => timer.Stop();

        void Refresh()
        {
            var url = getBaseUrl();
            IsRunning = url is not null;
            StatusDescription = url is null
                ? translations.Get("window.options.stopped")
                : translations.Format("window.options.running", url);
        }
    }

    public bool IsRunning
    {
        get => GetValue(IsRunningProperty);
        private set => SetValue(IsRunningProperty, value);
    }

    public string StatusDescription
    {
        get => GetValue(StatusDescriptionProperty);
        private set => SetValue(StatusDescriptionProperty, value);
    }
}
