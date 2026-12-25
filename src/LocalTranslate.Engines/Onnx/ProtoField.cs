namespace LocalTranslate.Engines.Onnx;

internal sealed class ProtoField(int number, ProtoWireType type)
{
    public int Number => number;
    public ProtoWireType Type => type;
    public ulong Scalar { get; init; }
    public ReadOnlyMemory<byte> Data { get; init; }
    public ProtoMessage? Message { get; set; }
}
