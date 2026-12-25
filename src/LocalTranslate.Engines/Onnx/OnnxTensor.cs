using System.Runtime.InteropServices;

namespace LocalTranslate.Engines.Onnx;

internal sealed class OnnxTensor(ProtoMessage tensor)
{
    private const int DimensionsField = 1;
    private const int TypeField = 2;
    private const int FloatDataField = 4;
    private const int RawDataField = 9;

    public const int FloatType = 1;
    public const int ByteType = 2;
    public const int SignedByteType = 3;

    public int ElementType => (int)tensor.Integers(TypeField).Single();

    public int[] Dimensions => [.. tensor.Integers(DimensionsField).Select(d => checked((int)d))];

    public ReadOnlyMemory<byte> RawData => tensor.Bytes(RawDataField);

    public float[] Floats()
    {
        var data = RawData.IsEmpty ? tensor.Bytes(FloatDataField) : RawData;
        return MemoryMarshal.Cast<byte, float>(data.Span).ToArray();
    }
}
