using System.Runtime.InteropServices;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Memory;

namespace LocalTranslate.Platform.Windows.Selection;

internal sealed class ClipboardSnapshot
{
    private const uint Text = 1;
    private const uint Bitmap = 2;
    private const uint MetafilePicture = 3;
    private const uint OemText = 7;
    private const uint Dib = 8;
    private const uint Palette = 9;
    private const uint UnicodeText = 13;
    private const uint EnhancedMetafile = 14;
    private const uint DibV5 = 17;
    private const uint FirstRegisteredFormat = 0xC000;
    private const long MaxBytes = 128L << 20;

    private static readonly HashSet<string> SkippedFormats = ["DataObject", "Ole Private Data"];

    private readonly List<(uint Format, byte[] Data)> _items = [];

    private ClipboardSnapshot()
    {
    }

    public static ClipboardSnapshot? Capture()
    {
        var formats = new List<uint>();
        for (var format = PInvoke.EnumClipboardFormats(0); format != 0; format = PInvoke.EnumClipboardFormats(format))
        {
            formats.Add(format);
        }

        var snapshot = new ClipboardSnapshot();
        long total = 0;
        foreach (var format in formats)
        {
            var name = NameOf(format);
            if (name == "FileContents")
            {
                return null;
            }

            if (SkippedFormats.Contains(name) || IsDerived(format, formats))
            {
                continue;
            }

            if (format is Bitmap or MetafilePicture or Palette or EnhancedMetafile)
            {
                continue;
            }

            var data = Read(format);
            if (data is null)
            {
                continue;
            }

            total += data.Length;
            if (total > MaxBytes)
            {
                return null;
            }

            snapshot._items.Add((format, data));
        }

        return formats.Count > 0 && snapshot._items.Count == 0 ? null : snapshot;
    }

    public bool Restore()
    {
        if (!PInvoke.EmptyClipboard())
        {
            return false;
        }

        var complete = true;
        foreach (var (format, data) in _items)
        {
            complete &= Write(format, data);
        }

        if (_items.Count > 0)
        {
            HideFromHistory();
        }

        return complete;
    }

    public static bool OfferText()
    {
        if (!PInvoke.EmptyClipboard())
        {
            return false;
        }

        HideFromHistory();
        PInvoke.SetClipboardData(UnicodeText, HANDLE.Null);
        return PInvoke.IsClipboardFormatAvailable(UnicodeText);
    }

    public static void ProvideText(string text) => Write(UnicodeText, MemoryMarshal.AsBytes($"{text}\0".AsSpan()).ToArray());

    public static string? ReadText()
    {
        var data = Read(UnicodeText);
        if (data is null)
        {
            return null;
        }

        var text = MemoryMarshal.Cast<byte, char>(data);
        var end = text.IndexOf('\0');
        return new string(end >= 0 ? text[..end] : text);
    }

    private static void HideFromHistory()
    {
        Write(PInvoke.RegisterClipboardFormat("ExcludeClipboardContentFromMonitorProcessing"), new byte[4]);
        Write(PInvoke.RegisterClipboardFormat("CanIncludeInClipboardHistory"), new byte[4]);
    }

    private static bool IsDerived(uint format, List<uint> all) =>
        (format is Text or OemText && all.Contains(UnicodeText)) || (format == Dib && all.Contains(DibV5));

    private static unsafe string NameOf(uint format)
    {
        if (format < FirstRegisteredFormat)
        {
            return "";
        }

        Span<char> buffer = stackalloc char[128];
        fixed (char* pointer = buffer)
        {
            var length = PInvoke.GetClipboardFormatName(format, pointer, buffer.Length);
            return new string(buffer[..length]);
        }
    }

    private static unsafe byte[]? Read(uint format)
    {
        var handle = PInvoke.GetClipboardData(format);
        if (handle.IsNull)
        {
            return null;
        }

        var memory = new HGLOBAL(handle.Value);
        var size = PInvoke.GlobalSize(memory);
        var pointer = PInvoke.GlobalLock(memory);
        if (pointer is null)
        {
            return null;
        }

        try
        {
            return new ReadOnlySpan<byte>(pointer, checked((int)size)).ToArray();
        }
        finally
        {
            PInvoke.GlobalUnlock(memory);
        }
    }

    private static unsafe bool Write(uint format, byte[] data)
    {
        var memory = PInvoke.GlobalAlloc(GLOBAL_ALLOC_FLAGS.GMEM_MOVEABLE, (nuint)Math.Max(data.Length, 1));
        if (memory.IsNull)
        {
            return false;
        }

        data.CopyTo(new Span<byte>(PInvoke.GlobalLock(memory), data.Length));
        PInvoke.GlobalUnlock(memory);

        if (!PInvoke.SetClipboardData(format, new HANDLE(memory.Value)).IsNull)
        {
            return true;
        }

        PInvoke.GlobalFree(memory);
        return false;
    }
}
