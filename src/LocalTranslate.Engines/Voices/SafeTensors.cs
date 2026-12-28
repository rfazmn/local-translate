using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace LocalTranslate.Engines.Voices;

internal static class SafeTensors
{
    private const int LengthSize = sizeof(long);

    public static Dictionary<string, float[]> Load(string path)
    {
        var file = File.ReadAllBytes(path);
        var headerLength = file.Length > LengthSize ? BinaryPrimitives.ReadInt64LittleEndian(file) : -1;
        if (headerLength <= 0 || headerLength > file.Length - LengthSize)
        {
            throw new InvalidDataException("The weights file is damaged.");
        }

        var data = file.AsSpan(LengthSize + (int)headerLength);
        var tensors = new Dictionary<string, float[]>(StringComparer.Ordinal);
        using var header = JsonDocument.Parse(file.AsMemory(LengthSize, (int)headerLength));
        foreach (var tensor in header.RootElement.EnumerateObject().Where(t => t.Name != "__metadata__"))
        {
            if (tensor.Value.GetProperty("dtype").GetString() != "F32")
            {
                throw new InvalidDataException("The weights have an unknown number format.");
            }

            var range = tensor.Value.GetProperty("data_offsets");
            tensors.Add(tensor.Name, MemoryMarshal.Cast<byte, float>(data[range[0].GetInt32()..range[1].GetInt32()]).ToArray());
        }

        return tensors;
    }
}
