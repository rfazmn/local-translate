using System.Buffers.Binary;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;
using LocalTranslate.Engines.Voices;
using Xunit;

namespace LocalTranslate.Tests;

public sealed class VoiceFilesTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void ForLength_MoreTokensThanRows_GivesTheLastRow()
    {
        var path = Path.Combine(_folder.Path, "voices.npz");
        using (var archive = ZipFile.Open(path, ZipArchiveMode.Create))
        {
            using var entry = archive.CreateEntry("anna.npy").Open();
            entry.Write(NumPy("<f4", "(3, 2)", 1, 2, 3, 4, 5, 6));
        }

        var styles = VoiceStyles.Load(path, "anna");
        Assert.Equal(2, styles.Width);
        Assert.Equal([1f, 2f], styles.ForLength(1));
        Assert.Equal([5f, 6f], styles.ForLength(3));
        Assert.Equal([5f, 6f], styles.ForLength(900));
        Assert.Throws<InvalidDataException>(() => VoiceStyles.Load(path, "ben"));
    }

    [Theory]
    [InlineData("<f2", "(1, 2)")]
    [InlineData("<f4", "(2, 2)")]
    [InlineData("<f4", "(2,)")]
    public void Parse_UnexpectedArray_IsRefused(string type, string shape) =>
        Assert.Throws<InvalidDataException>(() => VoiceStyles.Parse(NumPy(type, shape, 1, 2)));

    [Fact]
    public void Load_Weights_ReadsThemByName()
    {
        var path = Path.Combine(_folder.Path, "model.safetensors");
        var header = """{"__metadata__":{"format":"pt"},"a":{"dtype":"F32","shape":[1],"data_offsets":[0,4]},"b":{"dtype":"F32","shape":[2],"data_offsets":[4,12]}}"""u8;
        var length = new byte[sizeof(long)];
        BinaryPrimitives.WriteInt64LittleEndian(length, header.Length);
        File.WriteAllBytes(path, [.. length, .. header, .. MemoryMarshal.AsBytes<float>([1.5f, 2, 3])]);
        var weights = SafeTensors.Load(path);
        Assert.Equal([1.5f], weights["a"]);
        Assert.Equal([2f, 3f], weights["b"]);

        File.WriteAllBytes(path, [255, 255, 255, 255, 0, 0, 0, 0, 1]);
        Assert.Throws<InvalidDataException>(() => SafeTensors.Load(path));
    }

    private static byte[] NumPy(string type, string shape, params float[] values)
    {
        var header = $"{{'descr': '{type}', 'fortran_order': False, 'shape': {shape}, }}\n";
        return [0x93, .. "NUMPY"u8, 1, 0, (byte)header.Length, 0, .. Encoding.ASCII.GetBytes(header), .. MemoryMarshal.AsBytes<float>(values)];
    }
}
