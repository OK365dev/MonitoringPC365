using System.Runtime.InteropServices;
using System.Text;

namespace MonitoringPC365;

internal enum ClipboardStatus { Empty, Busy, Failed, Unsupported, Text, Truncated }

[Flags]
internal enum ClipboardFormats { None = 0, Image = 1, Files = 2, RichText = 4, Other = 8 }

internal readonly record struct ClipboardPreview(ClipboardStatus Status, string Text = "",
    ClipboardFormats Formats = ClipboardFormats.None);

internal static class WindowsClipboard
{
    private const uint UnicodeText = 13; // CF_UNICODETEXT
    internal const int Limit = 4096;

    internal static ClipboardPreview Read(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        // A null owner is sufficient for read-only access. Never empty or update the clipboard.
        if (!OpenClipboard(0))
            return new(ClipboardStatus.Busy);
        try
        {
            ClipboardFormats formats = ClipboardFormats.None;
            bool hasText = false;
            bool hasAnyFormat = false;
            uint id = 0;
            while ((id = EnumClipboardFormats(id)) != 0)
            {
                token.ThrowIfCancellationRequested();
                hasAnyFormat = true;
                // Windows can synthesize CF_UNICODETEXT from CF_TEXT and CF_OEMTEXT.
                if (id is UnicodeText or 1 or 7)
                    hasText = true;
                else
                    formats |= Classify(id, id >= 0xC000 ? RegisteredName(id) : null);
            }
            if (Marshal.GetLastPInvokeError() != 0)
                return new(ClipboardStatus.Failed);
            if (!hasText)
                return WithoutText(hasAnyFormat, formats);

            token.ThrowIfCancellationRequested();
            nint handle = GetClipboardData(UnicodeText);
            token.ThrowIfCancellationRequested();
            if (handle == 0)
                return new(ClipboardStatus.Failed, Formats: formats);
            nuint size = GlobalSize(handle);
            nint pointer = GlobalLock(handle);
            if (pointer == 0)
                return new(ClipboardStatus.Failed, Formats: formats);
            try
            {
                return CopyText(pointer, size) with { Formats = formats };
            }
            finally
            {
                GlobalUnlock(handle); // The clipboard owns the allocation.
            }
        }
        finally
        {
            CloseClipboard();
        }
    }

    internal static ClipboardPreview WithoutText(bool hasAnyFormat, ClipboardFormats formats) =>
        hasAnyFormat
            ? new(ClipboardStatus.Unsupported, Formats: formats == ClipboardFormats.None ? ClipboardFormats.Other : formats)
            : new(ClipboardStatus.Empty);

    internal static ClipboardPreview CopyText(nint pointer, nuint bytes)
    {
        // Inspect one extra code unit to distinguish an exact fit from a truncated prefix.
        int count = (int)Math.Min(bytes / sizeof(char), (nuint)(Limit + 1));
        bool needsLowSurrogate = false;
        for (int i = 0; i < count; i++)
        {
            char unit = (char)Marshal.ReadInt16(pointer, i * sizeof(char));
            if (needsLowSurrogate != char.IsLowSurrogate(unit))
                return new(ClipboardStatus.Failed);
            if (unit == '\0')
                return new(ClipboardStatus.Text, Marshal.PtrToStringUni(pointer, i)!);
            if (i == Limit)
            {
                int length = needsLowSurrogate ? i - 1 : i;
                return new(ClipboardStatus.Truncated, Marshal.PtrToStringUni(pointer, length)!);
            }
            needsLowSurrogate = char.IsHighSurrogate(unit);
        }
        return new(ClipboardStatus.Failed); // Short allocation without a terminator.
    }

    internal static ClipboardFormats Classify(uint id, string? name) => id switch
    {
        2 or 3 or 8 or 14 or 17 => ClipboardFormats.Image, // Bitmap, metafile, DIB, EMF, DIBV5
        15 => ClipboardFormats.Files, // CF_HDROP
        16 => ClipboardFormats.None, // CF_LOCALE accompanies text.
        _ => name?.ToUpperInvariant() switch
        {
            "PNG" or "JFIF" or "GIF" or "IMAGE/PNG" => ClipboardFormats.Image,
            "FILEGROUPDESCRIPTOR" or "FILEGROUPDESCRIPTORW" or "FILENAMEW" => ClipboardFormats.Files,
            "RICH TEXT FORMAT" or "HTML FORMAT" => ClipboardFormats.RichText,
            _ => ClipboardFormats.Other
        }
    };

    private static string? RegisteredName(uint id)
    {
        var name = new StringBuilder(256);
        return GetClipboardFormatName(id, name, name.Capacity) > 0 ? name.ToString() : null;
    }

    [DllImport("user32.dll")] private static extern bool OpenClipboard(nint owner);
    [DllImport("user32.dll")] private static extern bool CloseClipboard();
    [DllImport("user32.dll", SetLastError = true)] private static extern uint EnumClipboardFormats(uint previous);
    [DllImport("user32.dll")] private static extern nint GetClipboardData(uint format);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClipboardFormatName(uint format, StringBuilder name, int capacity);
    [DllImport("kernel32.dll")] private static extern nuint GlobalSize(nint handle);
    [DllImport("kernel32.dll")] private static extern nint GlobalLock(nint handle);
    [DllImport("kernel32.dll")] private static extern bool GlobalUnlock(nint handle);
}
