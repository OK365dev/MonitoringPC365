using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml;
using System.Xml.Linq;
using MonitoringPC365;

internal static class ClipboardSandbox
{
    private const string Marker = @"C:\MpcInput\clipboard-sandbox-test.marker";
    private const string Configuration = @"C:\MpcInput\clipboard-test.wsb";

    private static bool DisablesClipboardRedirection()
    {
        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersInDocument = 65536
        };
        using var stream = File.OpenRead(Configuration);
        using var reader = XmlReader.Create(stream, settings);
        var root = XDocument.Load(reader).Root;
        if (root is null || root.Name != "Configuration")
            return false;
        var entries = root.Descendants()
            .Where(e => e.Name.LocalName.Equals("ClipboardRedirection", StringComparison.OrdinalIgnoreCase))
            .ToArray();
        return entries is [var entry] && entry.Parent == root && entry.Name == "ClipboardRedirection"
            && !entry.HasElements && !entry.HasAttributes && entry.Value.Trim() == "Disable";
    }

    internal static int Run()
    {
        try
        {
            if (Environment.UserName != "WDAGUtilityAccount" ||
                File.ReadAllText(Marker).Trim() != "MonitoringPC365 M5-03 synthetic clipboard test" ||
                !DisablesClipboardRedirection())
                return 2;
        }
        catch
        {
            return 2;
        }

        string scenario = "empty";
        try
        {
            try
            {
                Clipboard.Clear();
                Check(ClipboardStatus.Empty);

                scenario = "Unicode";
                const string sample = "Příliš žluťoučký kůň 🐎";
                Clipboard.SetText(sample);
                Check(ClipboardStatus.Text, sample);

                scenario = "busy fixture open";
                // Vlastní HWND odliší držitele zámku od čtečky s nulovým HWND.
                using (var owner = new HwndSource(new HwndSourceParameters("Clipboard test") { WindowStyle = 0 }))
                {
                    if (!OpenClipboard(owner.Handle))
                        throw new InvalidOperationException();
                    try
                    {
                        scenario = "busy read";
                        var read = new Task<ClipboardPreview>(() => WindowsClipboard.Read(CancellationToken.None));
                        var thread = new Thread(read.RunSynchronously) { IsBackground = true };
                        thread.Start();
                        if (!thread.Join(TimeSpan.FromSeconds(5)))
                            throw new TimeoutException();
                        var result = read.GetAwaiter().GetResult();
                        if (result.Status != ClipboardStatus.Busy || !string.IsNullOrEmpty(result.Text))
                        {
                            scenario = $"busy read returned {result.Status}";
                            throw new InvalidOperationException();
                        }
                    }
                    finally
                    {
                        if (!CloseClipboard())
                        {
                            scenario = "busy fixture close";
                            throw new InvalidOperationException();
                        }
                    }
                }
                scenario = "retry";
                Check(ClipboardStatus.Text, sample);

                scenario = "limit";
                string prefix = new('A', 4095);
                Clipboard.SetText(prefix + "B");
                Check(ClipboardStatus.Text, prefix + "B");
                scenario = "surrogate pair";
                Clipboard.SetText(prefix + "🐎" + new string('C', 1000));
                Check(ClipboardStatus.Truncated, prefix);

                scenario = "files";
                Clipboard.SetFileDropList(new System.Collections.Specialized.StringCollection { Marker });
                Check(ClipboardStatus.Unsupported, format: ClipboardFormats.Files);

                scenario = "image";
                Clipboard.SetImage(BitmapSource.Create(1, 1, 96, 96, PixelFormats.Bgra32, null,
                    new byte[] { 0, 0, 0, 255 }, 4));
                Check(ClipboardStatus.Unsupported, format: ClipboardFormats.Image);

                scenario = "RTF";
                Clipboard.SetData(DataFormats.Rtf, @"{\rtf1 synthetic}");
                Check(ClipboardStatus.Unsupported, format: ClipboardFormats.RichText);
                scenario = "preview and reopen";
                CheckPreviewLifecycle();
                scenario = "cleanup";
            }
            finally
            {
                Clipboard.Clear();
            }
        }
        catch
        {
            Console.Error.WriteLine($"FAIL clipboard sandbox ({scenario})");
            return 1;
        }
        Console.WriteLine("OK clipboard sandbox");
        return 0;
    }

    private static void CheckPreviewLifecycle()
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var main = new MainWindow();
        try
        {
            main.Show();
            main.ClipboardTab.IsChecked = true;
            CheckDialog(main, "První vzorek 🐎");
            CheckDialog(main, "Druhý vzorek");
        }
        finally
        {
            main.Close();
            app.Shutdown();
        }
    }

    private static void CheckDialog(MainWindow main, string sample)
    {
        Clipboard.SetText(sample);
        ClipboardPreviewWindow? preview = null;
        bool matched = false;
        long deadline = Environment.TickCount64 + 10000;
        // ShowDialog spustí vlastní smyčku zpráv, časovač proto zapneme před kliknutím.
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
        timer.Tick += (_, _) =>
        {
            preview = main.OwnedWindows.OfType<ClipboardPreviewWindow>().FirstOrDefault();
            matched = preview?.PreviewText.Text == sample;
            if (!matched && Environment.TickCount64 < deadline)
                return;
            timer.Stop();
            if (preview is not null)
                preview.Close();
            else
                main.Close();
        };
        timer.Start();
        try
        {
            main.ShowClipboardButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }
        finally
        {
            timer.Stop();
        }
        if (!matched || preview?.PreviewText.Text != "")
            throw new InvalidOperationException();
    }

    private static void Check(ClipboardStatus status, string? text = null,
        ClipboardFormats format = ClipboardFormats.None)
    {
        var result = WindowsClipboard.Read(CancellationToken.None);
        if (result.Status != status || (result.Formats & format) != format ||
            (text is null ? !string.IsNullOrEmpty(result.Text) : result.Text != text))
            throw new InvalidOperationException();
    }

    [DllImport("user32.dll")]
    private static extern bool OpenClipboard(IntPtr owner);

    [DllImport("user32.dll")]
    private static extern bool CloseClipboard();
}
