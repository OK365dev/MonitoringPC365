using System.Windows;

namespace MonitoringPC365;

internal sealed class ClipboardReader(Func<CancellationToken, ClipboardPreview> read)
{
    private int reading;

    internal async Task<ClipboardPreview> ReadAsync(CancellationToken token)
    {
        // Delayed rendering can block GetClipboardData. Only the worker may release this slot.
        if (Interlocked.Exchange(ref reading, 1) != 0)
            return new(ClipboardStatus.Busy);
        return await Task.Run(() =>
        {
            try
            {
                return read(token);
            }
            finally
            {
                Volatile.Write(ref reading, 0);
            }
        }).WaitAsync(token).ConfigureAwait(false);
    }
}

public partial class ClipboardPreviewWindow : Window
{
    private static readonly ClipboardReader SharedReader = new(WindowsClipboard.Read);
    private readonly CancellationTokenSource lifetime = new();
    private readonly ClipboardReader reader;

    internal ClipboardPreviewWindow(ClipboardReader? source = null)
    {
        InitializeComponent();
        reader = source ?? SharedReader;
    }

    protected override async void OnContentRendered(EventArgs e)
    {
        base.OnContentRendered(e);
        if (!IsVisible)
            return;

        var token = lifetime.Token;
        try
        {
            var preview = await reader.ReadAsync(token);
            if (!token.IsCancellationRequested)
                Present(preview);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
    }

    private void Present(ClipboardPreview preview)
    {
        PreviewStatus.Text = preview.Status switch
        {
            ClipboardStatus.Empty => UiText.Get("Dialogs.ClipboardEmpty"),
            ClipboardStatus.Busy => UiText.Get("Dialogs.ClipboardBusy"),
            ClipboardStatus.Unsupported => UiText.Get("Dialogs.ClipboardUnsupported"),
            ClipboardStatus.Text when preview.Text.Length == 0 => UiText.Get("Dialogs.TextEmpty"),
            ClipboardStatus.Text => UiText.Get("Dialogs.PlainText"),
            ClipboardStatus.Truncated => UiText.Get("Dialogs.Truncated"),
            _ => UiText.Get("Dialogs.ClipboardError")
        };
        var types = new List<string>();
        if (preview.Formats.HasFlag(ClipboardFormats.Image)) types.Add(UiText.Get("Dialogs.Image"));
        if (preview.Formats.HasFlag(ClipboardFormats.Files)) types.Add(UiText.Get("Dialogs.Files"));
        if (preview.Formats.HasFlag(ClipboardFormats.RichText)) types.Add(UiText.Get("Dialogs.RichText"));
        if (preview.Formats.HasFlag(ClipboardFormats.Other)) types.Add(UiText.Get("Dialogs.OtherFormat"));
        PreviewFormats.Text = types.Count == 0 ? "" : UiText.Format("Dialogs.NoPreview", string.Join(", ", types));
        PreviewText.Text = preview.Text;
    }

    protected override void OnClosed(EventArgs e)
    {
        lifetime.Cancel();
        lifetime.Dispose();
        PreviewText.Text = PreviewFormats.Text = PreviewStatus.Text = "";
        base.OnClosed(e);
    }
}
