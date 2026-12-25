using LocalTranslate.Engines.Onnx;
using Xunit;

namespace LocalTranslate.Tests;

public class ProtoMessageTests
{
    private static byte[] Write(ProtoMessage message)
    {
        using var stream = new MemoryStream();
        message.WriteTo(stream);
        return stream.ToArray();
    }

    private static ProtoMessage Sample()
    {
        var child = new ProtoMessage();
        child.Add(1, new string('x', 300));
        child.Add(2, long.MaxValue);
        var message = new ProtoMessage();
        message.Add(1, 150);
        message.Add(7, child);
        message.Add(20, "end");
        return message;
    }

    [Fact]
    public void WriteTo_ParsedMessage_KeepsEveryByte()
    {
        var bytes = Write(Sample());
        var parsed = ProtoMessage.Parse(bytes);
        Assert.Equal(300, parsed.Message(7)!.Text(1).Length);
        Assert.Equal(long.MaxValue, parsed.Message(7)!.Integers(2).Single());
        Assert.Equal(bytes, Write(parsed));
    }

    [Fact]
    public void WriteTo_ChildWasReplaced_WritesNewChild()
    {
        var parsed = ProtoMessage.Parse(Write(Sample()));
        var replacement = new ProtoMessage();
        replacement.Add(1, "new");
        parsed.Replace(parsed.Message(7)!, replacement);
        var result = ProtoMessage.Parse(Write(parsed));
        Assert.Equal("new", result.Message(7)!.Text(1));
        Assert.Equal("end", result.Text(20));
    }

    [Fact]
    public void Integers_PackedValues_ReturnsAll() =>
        Assert.Equal([3, 270, 86942], ProtoMessage.Parse(new byte[] { 0x32, 0x06, 0x03, 0x8E, 0x02, 0x9E, 0xA7, 0x05 }).Integers(6));

    [Theory]
    [InlineData(new byte[] { 0x0A, 0x05, 0x01 })]
    [InlineData(new byte[] { 0x08, 0x80 })]
    [InlineData(new byte[] { 0x0B })]
    public void Parse_DamagedData_Throws(byte[] data) =>
        Assert.Throws<InvalidDataException>(() => ProtoMessage.Parse(data));
}
