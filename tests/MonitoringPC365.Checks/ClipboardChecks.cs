using System.Runtime.InteropServices;
using System.Windows.Threading;
using MonitoringPC365;
using static Program;

internal static class ClipboardChecks
{
    internal static void Run()
    {
        const string sample = "Příliš 🐎 <a href='test'>text</a>";
        string prefix = new('X', WindowsClipboard.Limit - 1);
        Require(Copy(sample + "\0ignored") == new ClipboardPreview(ClipboardStatus.Text, sample), "First terminator");
        Require(Copy("") == new ClipboardPreview(ClipboardStatus.Text), "Empty text");
        Require(Copy(prefix + "A") == new ClipboardPreview(ClipboardStatus.Text, prefix + "A"), "Exact limit");
        Require(Copy(prefix + "🐎") == new ClipboardPreview(ClipboardStatus.Truncated, prefix), "Split surrogate");
        Require(Copy(prefix + "A" + new string('Y', 100_000)) ==
            new ClipboardPreview(ClipboardStatus.Truncated, prefix + "A"), "Bounded copy");
        Require(Copy("X", 3).Status == ClipboardStatus.Failed, "Missing terminator");
        Require(Copy("\uD800").Status == ClipboardStatus.Failed &&
            Copy("\uDC00").Status == ClipboardStatus.Failed, "Unpaired surrogate");
        Require(WindowsClipboard.Classify(15, null) == ClipboardFormats.Files &&
            WindowsClipboard.Classify(17, null) == ClipboardFormats.Image &&
            WindowsClipboard.Classify(0xc000, "HTML Format") == ClipboardFormats.RichText &&
            WindowsClipboard.Classify(0xc000, "unknown") == ClipboardFormats.Other, "Format categories");
        var locale = WindowsClipboard.Classify(16, null);
        Require(locale == ClipboardFormats.None && WindowsClipboard.WithoutText(true, locale) ==
            new ClipboardPreview(ClipboardStatus.Unsupported, Formats: ClipboardFormats.Other) &&
            WindowsClipboard.WithoutText(false, ClipboardFormats.None).Status == ClipboardStatus.Empty,
            "Standalone CF_LOCALE vs. empty clipboard");
        CheckCancellation().GetAwaiter().GetResult();
    }

    private static ClipboardPreview Copy(string text, nuint? size = null)
    {
        nint pointer = Marshal.StringToHGlobalUni(text);
        try
        {
            return WindowsClipboard.CopyText(pointer, size ?? (nuint)((text.Length + 1) * sizeof(char)));
        }
        finally
        {
            Marshal.FreeHGlobal(pointer);
        }
    }

    private static async Task CheckCancellation()
    {
        using var lifetime = new CancellationTokenSource();
        var release = new TaskCompletionSource();
        var reader = new ClipboardReader(_ =>
        {
            release.Task.Wait(TimeSpan.FromSeconds(5));
            return new(ClipboardStatus.Text, "late");
        });
        try
        {
            var pending = reader.ReadAsync(lifetime.Token);
            lifetime.Cancel();
            try
            {
                await pending;
                throw new InvalidOperationException("Late result");
            }
            catch (OperationCanceledException) when (lifetime.IsCancellationRequested) { }
            Require((await reader.ReadAsync(default)).Status == ClipboardStatus.Busy, "Concurrent clipboard reads");
        }
        finally
        {
            release.SetResult();
        }
    }

    internal static void CheckWindow(MainWindow owner)
    {
        owner.ClipboardTab.IsChecked = true;
        owner.UpdateLayout();
        Require(owner.ShowClipboardButton.IsVisible && !owner.MemoryHistory.IsVisible, "Clipboard tab");
        const string sample = "<b>Žluťoučký 🐎</b>";
        var window = new ClipboardPreviewWindow(new ClipboardReader(_ =>
            new(ClipboardStatus.Text, sample, ClipboardFormats.Files))) { Owner = owner };
        bool shown = false;
        int ticks = 0;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
        timer.Tick += (_, _) =>
        {
            shown = window.PreviewText.Text == sample && window.PreviewFormats.Text.Contains(UiText.Get("Dialogs.Files"))
                && window.Title == UiText.Get("Dialogs.ClipboardTitle");
            if (shown || ++ticks >= 60)
                window.Close();
        };
        timer.Start();
        window.ShowDialog();
        timer.Stop();
        Require(shown && window.PreviewText.Text == "" && window.PreviewFormats.Text == "", "Discard preview");
        owner.OverviewTab.IsChecked = true;
    }
}
