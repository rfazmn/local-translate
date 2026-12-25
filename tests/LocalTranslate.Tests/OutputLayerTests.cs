using LocalTranslate.Engines.Onnx;
using Xunit;

namespace LocalTranslate.Tests;

public sealed class OutputLayerTests : IDisposable
{
    private const int TensorDimensionsField = 1;
    private const int TensorTypeField = 2;
    private const int TensorDataField = 9;
    private const float Scale = 0.004f;

    private readonly TemporaryFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Theory]
    [InlineData(0, 0)]
    [InlineData(6, 0)]
    [InlineData(4096, 0)]
    [InlineData(100, 1)]
    [InlineData(100, 255)]
    public void Open_DamagedFile_IsRejectedAndReleased(int length, byte value)
    {
        var path = Path.Combine(_folder.Path, "output.bin");
        File.WriteAllBytes(path, [.. Enumerable.Repeat(value, length)]);
        Assert.Throws<InvalidDataException>(() => new OutputTable(path));
        File.Delete(path);
    }

    [Theory]
    [InlineData(1024, 1, 128)]
    [InlineData(1024, 4, 128)]
    [InlineData(512, 2, 127)]
    [InlineData(512, 6, 101)]
    [InlineData(20, 4, 128)]
    public void Compute_RandomWeights_RanksLikePlainMultiplication(int size, int rows, int zeroPoint)
    {
        const int Vocabulary = 5000;
        var random = new Random(size + rows);
        var weights = new byte[Vocabulary * size];
        random.NextBytes(weights);
        var bias = Enumerable.Range(0, Vocabulary).Select(_ => random.NextSingle()).ToArray();
        var hidden = Enumerable.Range(0, rows * size).Select(_ => (random.NextSingle() - 0.5f) * 8).ToArray();
        int[] tokens = [.. Enumerable.Range(0, Vocabulary).Where(t => t % 7 != 0)];

        var path = Path.Combine(_folder.Path, "output.bin");
        new OutputWeights(Tensor(weights, Vocabulary, size), bias, Scale).Save(path, tokens);
        using var table = new OutputTable(path);
        var logits = new float[rows * tokens.Length];
        new OutputLayer(table, 2).Compute(hidden, rows, logits);

        for (var row = 0; row < rows; row++)
        {
            var first = Expected(row, 0);
            for (var i = 97; i < tokens.Length; i += 97)
            {
                var difference = logits[(row * tokens.Length) + i] - logits[row * tokens.Length];
                Assert.Equal(Expected(row, i) - first, difference, 0.04);
            }
        }

        double Expected(int row, int i)
        {
            var expected = (double)bias[tokens[i]];
            for (var d = 0; d < size; d++)
            {
                expected += (weights[(tokens[i] * size) + d] - zeroPoint) * (double)Scale * hidden[(row * size) + d];
            }

            return expected;
        }
    }

    [Fact]
    public unsafe void DotProducts_LargestValues_DoesNotOverflow()
    {
        const int Size = 1024;
        const short Largest = 16383;
        var weights = new sbyte[Size];
        var states = new short[4 * Size];
        Array.Fill(weights, sbyte.MinValue);
        Array.Fill(states, Largest);
        var sums = new int[4];
        fixed (sbyte* w = weights)
        fixed (short* s = states)
        {
            OutputLayer.DotProducts(w, s, Size, 4, sums);
        }

        Assert.All(sums, sum => Assert.Equal(-128 * Largest * Size, sum));
    }

    private static OnnxTensor Tensor(byte[] data, int rows, int columns)
    {
        using var stream = new MemoryStream();
        var header = new ProtoMessage();
        header.Add(TensorDimensionsField, rows);
        header.Add(TensorDimensionsField, columns);
        header.Add(TensorTypeField, OnnxTensor.ByteType);
        header.WriteTo(stream);
        stream.WriteByte((TensorDataField << 3) | 2);
        for (var length = data.Length; length > 0; length >>= 7)
        {
            stream.WriteByte((byte)(length >= 0x80 ? length | 0x80 : length));
        }

        stream.Write(data);
        return new OnnxTensor(ProtoMessage.Parse(stream.ToArray()));
    }
}
