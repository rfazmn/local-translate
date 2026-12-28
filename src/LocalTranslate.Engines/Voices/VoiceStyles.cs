using System.Buffers.Binary;
using System.Globalization;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace LocalTranslate.Engines.Voices;

internal sealed partial class VoiceStyles
{
    private const int PrefixSize = 10;
    private const int HeaderLengthOffset = 8;

    private readonly float[] _values;
    private readonly int _rows;

    private VoiceStyles(float[] values, int rows, int width)
    {
        _values = values;
        _rows = rows;
        Width = width;
    }

    public int Width { get; }

    public static VoiceStyles Load(string archivePath, string voice)
    {
        using var archive = ZipFile.OpenRead(archivePath);
        var entry = archive.GetEntry($"{voice}.npy") ?? throw new InvalidDataException($"The voice '{voice}' is missing.");
        using var stream = entry.Open();
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return Parse(buffer.ToArray());
    }

    public static VoiceStyles Parse(ReadOnlySpan<byte> array)
    {
        if (array.Length < PrefixSize || !array[1..].StartsWith("NUMPY\u0001"u8))
        {
            throw new InvalidDataException("The voice is not a NumPy array.");
        }

        var headerLength = BinaryPrimitives.ReadUInt16LittleEndian(array[HeaderLengthOffset..]);
        var header = Encoding.ASCII.GetString(array.Slice(PrefixSize, headerLength));
        if (!header.Contains("'<f4'", StringComparison.Ordinal) || Shape().Match(header) is not { Success: true } shape)
        {
            throw new InvalidDataException("The voice has an unknown number format.");
        }

        var rows = int.Parse(shape.Groups[1].Value, CultureInfo.InvariantCulture);
        var width = int.Parse(shape.Groups[2].Value, CultureInfo.InvariantCulture);
        var values = MemoryMarshal.Cast<byte, float>(array[(PrefixSize + headerLength)..]).ToArray();
        return values.Length == rows * width ? new VoiceStyles(values, rows, width) : throw new InvalidDataException("The voice is incomplete.");
    }

    public float[] ForLength(int tokens) => _values.AsSpan(Math.Min(tokens, _rows) * Width - Width, Width).ToArray();

    [GeneratedRegex(@"'shape': \((\d+), (\d+)\)")]
    private static partial Regex Shape();
}
