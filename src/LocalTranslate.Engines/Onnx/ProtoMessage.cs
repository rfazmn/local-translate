using System.Text;

namespace LocalTranslate.Engines.Onnx;

internal sealed class ProtoMessage
{
    private readonly List<ProtoField> _fields = [];

    public static ProtoMessage Parse(ReadOnlyMemory<byte> data)
    {
        var message = new ProtoMessage();
        var position = 0;
        while (position < data.Length)
        {
            var tag = ReadVarint(data.Span, ref position);
            var number = checked((int)(tag >> 3));
            var type = (ProtoWireType)(tag & 7);
            switch (type)
            {
                case ProtoWireType.Varint:
                    message._fields.Add(new ProtoField(number, type) { Scalar = ReadVarint(data.Span, ref position) });
                    break;
                case ProtoWireType.Fixed32:
                    message._fields.Add(new ProtoField(number, type) { Data = Take(data, ref position, sizeof(uint)) });
                    break;
                case ProtoWireType.Fixed64:
                    message._fields.Add(new ProtoField(number, type) { Data = Take(data, ref position, sizeof(ulong)) });
                    break;
                case ProtoWireType.LengthDelimited:
                    var length = checked((int)ReadVarint(data.Span, ref position));
                    message._fields.Add(new ProtoField(number, type) { Data = Take(data, ref position, length) });
                    break;
                default:
                    throw new InvalidDataException("The model file is damaged.");
            }
        }

        return message;
    }

    public IEnumerable<ProtoMessage> Messages(int number) =>
        _fields.Where(f => f.Number == number).Select(f => f.Message ??= Parse(f.Data));

    public ProtoMessage? Message(int number) => Messages(number).FirstOrDefault();

    public IEnumerable<string> Texts(int number) =>
        _fields.Where(f => f.Number == number).Select(f => Encoding.UTF8.GetString(f.Data.Span));

    public string Text(int number) => Texts(number).FirstOrDefault() ?? "";

    public ReadOnlyMemory<byte> Bytes(int number) => _fields.Find(f => f.Number == number)?.Data ?? default;

    public IEnumerable<long> Integers(int number)
    {
        foreach (var field in _fields.Where(f => f.Number == number))
        {
            if (field.Type == ProtoWireType.Varint)
            {
                yield return (long)field.Scalar;
                continue;
            }

            for (var position = 0; position < field.Data.Length;)
            {
                yield return (long)ReadVarint(field.Data.Span, ref position);
            }
        }
    }

    public void Add(int number, long value) =>
        _fields.Add(new ProtoField(number, ProtoWireType.Varint) { Scalar = (ulong)value });

    public void Add(int number, string value) =>
        _fields.Add(new ProtoField(number, ProtoWireType.LengthDelimited) { Data = Encoding.UTF8.GetBytes(value) });

    public void Add(int number, ProtoMessage value) =>
        _fields.Add(new ProtoField(number, ProtoWireType.LengthDelimited) { Message = value });

    public void Remove(ProtoMessage child) => _fields.RemoveAll(f => ReferenceEquals(f.Message, child));

    public void Replace(ProtoMessage child, ProtoMessage replacement) =>
        _fields.Single(f => ReferenceEquals(f.Message, child)).Message = replacement;

    public void WriteTo(Stream stream)
    {
        foreach (var field in _fields)
        {
            WriteVarint(stream, Tag(field));
            switch (field.Type)
            {
                case ProtoWireType.Varint:
                    WriteVarint(stream, field.Scalar);
                    break;
                case ProtoWireType.LengthDelimited:
                    WriteVarint(stream, (ulong)PayloadSize(field));
                    WritePayload(stream, field);
                    break;
                default:
                    stream.Write(field.Data.Span);
                    break;
            }
        }
    }

    private static void WritePayload(Stream stream, ProtoField field)
    {
        if (field.Message is null)
        {
            stream.Write(field.Data.Span);
        }
        else
        {
            field.Message.WriteTo(stream);
        }
    }

    private long Size()
    {
        var size = 0L;
        foreach (var field in _fields)
        {
            size += VarintSize(Tag(field));
            size += field.Type switch
            {
                ProtoWireType.Varint => VarintSize(field.Scalar),
                ProtoWireType.LengthDelimited => VarintSize((ulong)PayloadSize(field)) + PayloadSize(field),
                _ => field.Data.Length,
            };
        }

        return size;
    }

    private static long PayloadSize(ProtoField field) => field.Message?.Size() ?? field.Data.Length;

    private static ulong Tag(ProtoField field) => ((ulong)field.Number << 3) | (uint)field.Type;

    private static ReadOnlyMemory<byte> Take(ReadOnlyMemory<byte> data, ref int position, int length)
    {
        if (length > data.Length - position)
        {
            throw new InvalidDataException("The model file is damaged.");
        }

        var result = data.Slice(position, length);
        position += length;
        return result;
    }

    private static ulong ReadVarint(ReadOnlySpan<byte> data, ref int position)
    {
        var value = 0UL;
        for (var shift = 0; shift < 64 && position < data.Length; shift += 7)
        {
            var part = data[position++];
            value |= (ulong)(part & 0x7F) << shift;
            if (part < 0x80)
            {
                return value;
            }
        }

        throw new InvalidDataException("The model file is damaged.");
    }

    private static void WriteVarint(Stream stream, ulong value)
    {
        while (value >= 0x80)
        {
            stream.WriteByte((byte)(value | 0x80));
            value >>= 7;
        }

        stream.WriteByte((byte)value);
    }

    private static int VarintSize(ulong value)
    {
        var size = 1;
        while (value >= 0x80)
        {
            value >>= 7;
            size++;
        }

        return size;
    }
}
