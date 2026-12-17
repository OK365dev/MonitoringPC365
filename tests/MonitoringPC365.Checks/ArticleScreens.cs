using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Documents;
using Microsoft.Web.WebView2.Core;
using MonitoringPC365;
using MonitoringPC365.Collector;

internal static class ArticleScreens
{
    private const int MiB = 1 << 20;
    private static string outputDirectory = "docs/clanek";
    private const string Disk = "0 D:";
    private static readonly DateTimeOffset Minute = new(2026, 12, 14, 14, 32, 0, TimeSpan.FromHours(1));
    private static readonly int[] Writes = [2, 4, 8, 12, 4, 2, 8, 24];
    private static readonly string[] Parents = ["ChatGPT.exe", "codex.exe"];
    private static readonly ProcessRow Writer = new("pwsh", 18420, 286 * MiB, 18.4, MiB, 24 * MiB,
        @"C:\Program Files\PowerShell\7\pwsh.exe", Minute.AddSeconds(-20).ToFileTime());

    private sealed class DemoClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Minute.AddMinutes(1).ToUniversalTime();
    }

    public static int Run(bool m5 = false)
    {
        if (m5)
            outputDirectory = ".artifacts/article-m5";
        else
            UiText.Initialize("cs");
        Directory.CreateDirectory(outputDirectory);
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Startup += async (_, _) =>
        {
            try
            {
                if (m5)
                {
                    Dashboard(memory: true);
                    ClipboardExample();
                }
                else
                {
                    var report = CreateReport();
                    Dashboard();
                    Details(report);
                    Tables(report);
                    await Diagram(report);
                }
                app.Shutdown(0);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
                app.Shutdown(1);
            }
        };
        return app.Run();
    }

    private static DiskReport CreateReport()
    {
        var journal = new DiskJournal(new DemoClock());
        var events = new List<Transfer>();
        string[] names = ["strom.txt", "odkazy.csv", "soubory.jsonl", "soubory.jsonl", "otisky.csv",
            "otisky.csv", "obsah.jsonl", "obsah.jsonl"];
        for (int i = 0; i < Writes.Length; i++)
        {
            var second = Minute.AddSeconds(20 + i);
            Add(second, 1, @"D:\AI\Atlas\data\manifest.jsonl", false);
            Add(second, Writes[i], @"D:\AI\Atlas\index\" + names[i], true);
        }
        void Add(DateTimeOffset second, int size, string path, bool write)
        {
            int blocks = size * 4;
            for (int i = 0; i < blocks; i++)
            {
                long time = second.AddMilliseconds((write ? 110 + 840 * i / (blocks - 1) : 10 + i * 18)).ToFileTime();
                var io = new Transfer(time, Writer.Pid, Writer.Created, Writer.Name, null, path, write, MiB / 4);
                events.Add(io);
                events.Add(io with { Disk = 0, FileTime = time + TimeSpan.TicksPerMillisecond * 2 });
            }
        }
        long start = Minute.ToFileTime();
        journal.Start(new TraceBatch(start, 0, []));
        foreach (var batch in events.OrderBy(t => t.FileTime).Chunk(TraceProtocol.BatchLimit))
            journal.Append(new TraceBatch(start, 0, batch));
        var result = journal.Report(Minute.AddSeconds(20), Minute.AddSeconds(28), Disk, Writer);
        if (result.PhysicalWritten != 64 * MiB || result.LogicalWritten != result.PhysicalWritten ||
            result.Physical.Length != 6 || result.LargestKnownWrite()?.Written != 32 * MiB)
            throw new InvalidDataException("Inconsistent demo data");
        return result;
    }

    private static void ClipboardExample()
    {
        var dialog = new ClipboardPreviewWindow(new ClipboardReader(_ => throw new InvalidOperationException()));
        dialog.PreviewStatus.Text = UiText.Get("Dialogs.PlainText");
        dialog.PreviewText.Text = UiText.LanguageCode == "en"
            ? "Test report\n\nInterval: 14:32:20 – 14:32:28\nMeasurement complete."
            : "Zkušební protokol\n\nInterval: 14:32:20 – 14:32:28\nMěření dokončeno.";
        Save(dialog, 680, 410, $"clipboard-{UiText.LanguageCode}", dialog.Title);
        dialog.Close();
    }

    private static void Dashboard(bool memory = false)
    {
        var window = new MainWindow();
        var samples = new List<Sample>();
        var random = new Random(365);
        for (int t = 0; t < 60; t++)
        {
            bool writing = t is >= 21 and <= 28;
            double written = writing ? Writes[t - 21] : random.NextDouble() * 0.3;
            double read = writing ? 1 : (t is > 10 and < 20 ? 2 + random.NextDouble() * 4 : random.NextDouble() * 0.5);
            var disk = new DiskStats(read * MiB, written * MiB, 1 + written * 2.4,
                Math.Round((written + read) * 4), 0.45 + written * 0.12);
            ProcessRow[] rows = [
                Writer with { Written = writing ? written * MiB : 0, Read = writing ? MiB : 0 },
                new("codex", 16128, 352 * MiB, 3.2, 96 * 1024, 32 * 1024),
                new("ChatGPT", 9340, 504 * MiB, 1.8, 48 * 1024, 16 * 1024),
                new("System", 4, 12 * MiB, 0.8, 24 * 1024, 12 * 1024),
                new("explorer", 4768, 158 * MiB, 0.4, 4096, 1024),
                new("SearchIndexer", 7256, 86 * MiB, 0.1, 2048, 512),
                new("MonitoringPC365", 12532, 122 * MiB, 0.7, 1024, 0)
            ];
            double cpu = 7 + random.NextDouble() * 6 + written * 1.2;
            var sample = new Sample(Minute.AddSeconds(t), (t + 1) * 1000, new Dictionary<string, DiskStats>
                { [Disk] = disk, [DiskStats.All] = disk }, cpu,
                MemoryStats.FromPages(4096, 4_000_000, (ulong)(2_480_000 - 800 * t), 2_000_000, 6_000_000), rows, 0);
            if (memory)
            {
                int peak = Math.Max(0, 8 - Math.Abs(t - 28));
                sample = sample with
                {
                    Memory = MemoryStats.FromPages(4096, 4_194_304, (ulong)(2_480_000 - peak * 80_000),
                        (ulong)(2_000_000 + peak * 80_000), 6_000_000),
                    Cache = new CacheStats((320 + peak * 16L) * MiB, (1600 - peak * 80L) * MiB)
                };
            }
            window.Present(sample);
            samples.Add(sample);
        }
        window.DiskPicker.SelectedValue = Disk;
        window.Pause.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if (memory)
        {
            window.MemoryTab.IsChecked = true;
            window.SelectInterval(samples[20], samples[28]);
            Save(window, 1170, 755, $"memory-{UiText.LanguageCode}", UiText.Get("Main.Memory") + "  ·  14:32:20 – 14:32:28");
            return;
        }
        window.SelectSample(samples[28]);
        window.Etw.Content = "Zastavit ETW";
        window.Rows.SelectedIndex = 0;
        Save(window, 1170, 755, "01-disk-D", "Špička zápisu na disku D:");
        window.SelectInterval(samples[20], samples[28]);
        window.Rows.SelectedIndex = 0;
        Save(window, 1170, 755, "02-interval", "Vybraný interval  ·  8 sekund");
    }

    private static void Details(DiskReport report)
    {
        var dialog = new ProcessDetailsWindow(Writer, Minute.AddSeconds(28), () => report);
        var details = new ProcessDetails(ProcessDetails.Explain(Writer.Name, "PowerShell", "PowerShell",
            new FileSignature(false, null, "Neověřeno")), "PowerShell", "PowerShell", "7.6.9",
            new FileSignature(false, null, "Neověřeno"));
        dialog.PresentDetails(details, Parents);
        Save(dialog, 700, 640, "03-proces", "Detail procesu");
    }

    private static void Tables(DiskReport report)
    {
        var dialog = new FileActivityWindow(() => report, Writer);
        Save(dialog, 1230, 461, "04-zapisy", "Disk 0  ·  D:  ·  fyzické přenosy");
        dialog.Logical.IsChecked = true;
        Save(dialog, 1230, 461, "05-soubory", "Souborové požadavky procesu");
    }

    private static async Task Diagram(DiskReport report)
    {
        var trace = new ProcessTrace(Writer, Minute.AddSeconds(28), Parents, report);
        var window = new TraceWindow(trace)
        {
            WindowStyle = WindowStyle.None, ShowInTaskbar = false, ShowActivated = false,
            WindowStartupLocation = WindowStartupLocation.Manual, Left = -4500, Top = 0,
            Width = 1920, Height = 1150
        };
        window.Show();
        try
        {
            var viewer = window.Viewer;
            for (int i = 0; i < 80; i++)
            {
                await Task.Delay(150);
                if (viewer.CoreWebView2 is not { } browser ||
                    await browser.ExecuteScriptAsync("document.getElementById('node-process')?.textContent.includes('pwsh')") != "true")
                    continue;
                viewer.ZoomFactor = 1.5;
                await browser.ExecuteScriptAsync("if(document.documentElement.dataset.theme !== 'dark') document.getElementById('btn-theme').click()");
                await Task.Delay(800);
                using var buffer = new MemoryStream();
                await browser.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, buffer);
                buffer.Position = 0;
                var image = BitmapFrame.Create(buffer, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                var layout = (DockPanel)window.Content;
                layout.Children.Remove(viewer);
                layout.Children.Add(new Image { Source = image, Stretch = Stretch.Fill });
                window.Content = null;
                int height = 108 + (int)Math.Round(1280.0 * image.PixelHeight / image.PixelWidth);
                SaveElement(layout, 1280, height, "06-archify", "Archify  ·  původ procesu a zápis");
                return;
            }
            throw new TimeoutException("Diagram not ready");
        }
        finally { window.Close(); }
    }

    private static void Save(Window window, int width, int height, string name, string title)
    {
        var content = (FrameworkElement)window.Content;
        window.Content = null;
        content.Resources.MergedDictionaries.Add(window.Resources);
        content.DataContext = window.DataContext;
        SaveElement(content, width, height, name, title);
        content.Resources.MergedDictionaries.Remove(window.Resources);
        window.Content = content;
    }

    private static void SaveElement(FrameworkElement content, int width, int height, string name, string title)
    {
        var panel = new DockPanel { Background = Brush("#0C121C"), UseLayoutRounding = true,
            Language = UiText.XamlLanguage };
        TextElement.SetFontFamily(panel, new FontFamily("Segoe UI"));
        TextElement.SetForeground(panel, Brushes.White);
        TextElement.SetFontSize(panel, 14);
        var bar = new DockPanel { Background = Brush("#18283C"), Height = 46 };
        DockPanel.SetDock(bar, Dock.Bottom);
        var label = new TextBlock { Text = UiText.LanguageCode == "en" ? "SIMULATION" : "SIMULACE", Foreground = Brush("#70E5CB"),
            FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(18,0,22,0) };
        DockPanel.SetDock(label, Dock.Right);
        bar.Children.Add(label);
        bar.Children.Add(new TextBlock { Text = "MonitoringPC365     /     " + title, Foreground = Brush("#C3D7EC"),
            FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(22,0,0,0) });
        panel.Children.Add(bar);
        panel.Children.Add(content);
        var size = new Size(width, height + 46);
        panel.Measure(size);
        panel.Arrange(new Rect(size));
        panel.UpdateLayout();
        var bitmap = new RenderTargetBitmap(width * 2, (height + 46) * 2, 192, 192, PixelFormats.Pbgra32);
        bitmap.Render(panel);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bitmap));
        using var output = File.Create(Path.Combine(outputDirectory, name + ".png"));
        png.Save(output);
        panel.Children.Remove(content);
        Console.WriteLine($"{name}: {bitmap.PixelWidth} x {bitmap.PixelHeight}");
    }

    private static SolidColorBrush Brush(string color) => new((Color)ColorConverter.ConvertFromString(color));
}
