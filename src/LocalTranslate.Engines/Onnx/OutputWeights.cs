using System.Runtime.InteropServices;

namespace LocalTranslate.Engines.Onnx;

internal sealed record OutputWeights(OnnxTensor Table, float[] Bias, float Scale)
{
    private const int SignBit = 0x80;

    public void Save(string path, int[] tokens)
    {
        var size = Table.Dimensions[1];
        var flip = Table.ElementType switch
        {
            OnnxTensor.ByteType => (byte)SignBit,
            OnnxTensor.SignedByteType => (byte)0,
            _ => throw new InvalidDataException("The model's word table is quantized in an unknown way."),
        };

        using var stream = File.Create(path, 1 << 20);
        stream.Write(MemoryMarshal.AsBytes<int>([size, tokens.Length]));
        stream.Write(MemoryMarshal.AsBytes<float>([Scale]));
        stream.Write(MemoryMarshal.AsBytes<int>(tokens));
        stream.Write(MemoryMarshal.AsBytes<float>(Array.ConvertAll(tokens, t => Bias[t])));

        var row = new byte[size];
        foreach (var token in tokens)
        {
            Table.RawData.Span.Slice(token * size, size).CopyTo(row);
            for (var i = 0; i < row.Length; i++)
            {
                row[i] ^= flip;
            }

            stream.Write(row);
        }
    }
}
