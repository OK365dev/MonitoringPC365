using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace MonitoringPC365;

internal sealed class TraceWindow : Window
{
    private readonly WebView2 viewer = new();
    private readonly ProcessTrace trace;

    public TraceWindow(ProcessTrace trace)
    {
        this.trace = trace;
        Title = $"MonitoringPC365 · Archify · {trace.Row.Name}";
        Width = 1080;
        Height = 720;
        MinWidth = 640;
        MinHeight = 440;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var layout = new DockPanel { Background = new SolidColorBrush(Color.FromRgb(12, 18, 28)) };
        if (trace.Report?.LargestKnownWrite() is { } file)
        {
            var info = new StackPanel { Margin = new Thickness(24, 14, 24, 16) };
            DockPanel.SetDock(info, Dock.Top);
            info.Children.Add(Line(trace.Chain, 17, "#79F4D3"));
            info.Children.Add(Line($"Největší zobrazený zápis se známou cestou · {file.DiskText} · " +
                $"{file.FirstWriteText} – {file.LastWriteText} · {file.WrittenText}", 14, "#FFB467"));
            info.Children.Add(Line(file.File, 16, "#F1F5FC"));
            layout.Children.Add(info);
        }
        layout.Children.Add(viewer);
        Content = layout;
        Loaded += InitializeViewer;
        Closed += (_, _) => viewer.Dispose();
    }

    internal WebView2 Viewer => viewer;

    private static TextBlock Line(string text, int size, string color) => new()
    {
        Text = text, ToolTip = text, FontSize = size, FontWeight = FontWeights.SemiBold,
        TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 3, 0, 0),
        Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color))
    };

    private async void InitializeViewer(object sender, RoutedEventArgs e)
    {
        Loaded -= InitializeViewer;
        try
        {
            viewer.CreationProperties = new CoreWebView2CreationProperties
            {
                UserDataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "MonitoringPC365", "Viewer"),
                IsInPrivateModeEnabled = true
            };
            await viewer.EnsureCoreWebView2Async();
            if (!IsVisible)
                return;
            var browser = viewer.CoreWebView2;
            browser.Settings.AreHostObjectsAllowed = false;
            browser.Settings.IsWebMessageEnabled = false;
            browser.Settings.AreDevToolsEnabled = false;
            browser.Settings.AreDefaultContextMenusEnabled = false;
            browser.Settings.IsStatusBarEnabled = false;
            browser.NewWindowRequested += (_, args) => args.Handled = true;
            browser.DownloadStarting += (_, args) => args.Cancel = true;
            browser.PermissionRequested += (_, args) => args.State = CoreWebView2PermissionState.Deny;
            bool initialDocument = true;
            browser.NavigationStarting += (_, args) =>
            {
                if (initialDocument)
                {
                    // NavigateToString uses an internal data URI on some WebView2 runtimes.
                    initialDocument = false;
                    if (args.Uri.StartsWith("data:text/html", StringComparison.OrdinalIgnoreCase))
                        return;
                }
                if (args.Uri != "about:blank" && !args.Uri.StartsWith("about:blank#", StringComparison.Ordinal))
                    args.Cancel = true;
            };
            browser.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All);
            browser.WebResourceRequested += (_, args) =>
            {
                if (args.Request.Uri.StartsWith("https:", StringComparison.OrdinalIgnoreCase) ||
                    args.Request.Uri.StartsWith("http:", StringComparison.OrdinalIgnoreCase) ||
                    args.Request.Uri.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
                    args.Response = browser.Environment.CreateWebResourceResponse(null, 403, "Blocked", "");
            };
            browser.NavigateToString(trace.Render());
        }
        catch (Exception ex) when (ex is COMException or InvalidOperationException or ArgumentException
            or IOException or UnauthorizedAccessException or WebView2RuntimeNotFoundException)
        {
            if (IsVisible)
                Content = new TextBlock
                {
                    Text = $"Diagram nelze načíst (0x{ex.HResult:X8}). Zkontrolujte dostupnost Microsoft Edge WebView2 Runtime.",
                    Margin = new Thickness(24), TextWrapping = TextWrapping.Wrap
                };
        }
    }
}
