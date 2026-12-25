using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

namespace LocalTranslate.Engines.Onnx;

internal sealed unsafe class OutputLayer
{
    private const int RowsPerTask = 4096;

    private readonly sbyte* _weights;
    private readonly float[] _bias;
    private readonly float _scale;
    private readonly int _size;
    private readonly int _quantizationLimit;
    private readonly ParallelOptions _parallelism;

    public OutputLayer(OutputTable table, int threads)
    {
        _weights = table.Weights;
        _bias = table.Bias;
        _scale = table.Scale;
        _size = table.ModelSize;
        _quantizationLimit = (int)Math.Min(short.MaxValue, int.MaxValue / (128L * _size));
        _parallelism = new ParallelOptions { MaxDegreeOfParallelism = threads };
    }

    public int VocabularySize => _bias.Length;

    public void Compute(ReadOnlySpan<float> hidden, int rows, float[] logits)
    {
        var quantized = new short[rows * _size];
        var scales = new float[rows];
        for (var row = 0; row < rows; row++)
        {
            scales[row] = _scale * Quantize(hidden.Slice(row * _size, _size), quantized.AsSpan(row * _size, _size));
        }

        var tasks = (VocabularySize + RowsPerTask - 1) / RowsPerTask;
        Parallel.For(0, tasks, _parallelism, task =>
        {
            var start = task * RowsPerTask;
            var end = Math.Min(start + RowsPerTask, VocabularySize);
            ComputeTokens(start, end, quantized, scales, logits);
        });
    }

    private float Quantize(ReadOnlySpan<float> values, Span<short> result)
    {
        var max = 0f;
        foreach (var value in values)
        {
            max = Math.Max(max, Math.Abs(value));
        }

        if (max == 0)
        {
            result.Clear();
            return 0;
        }

        var factor = _quantizationLimit / max;
        for (var i = 0; i < values.Length; i++)
        {
            result[i] = (short)MathF.Round(values[i] * factor);
        }

        return 1 / factor;
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private void ComputeTokens(int start, int end, short[] hidden, float[] scales, float[] logits)
    {
        Span<int> sums = stackalloc int[4];
        fixed (short* states = hidden)
        {
            for (var token = start; token < end; token++)
            {
                var weights = _weights + ((long)token * _size);
                for (var row = 0; row < scales.Length; row += 4)
                {
                    var count = Math.Min(4, scales.Length - row);
                    DotProducts(weights, states + (row * _size), _size, count, sums);
                    for (var i = 0; i < count; i++)
                    {
                        logits[((row + i) * VocabularySize) + token] = (sums[i] * scales[row + i]) + _bias[token];
                    }
                }
            }
        }
    }

    internal static void DotProducts(sbyte* weights, short* states, int size, int count, Span<int> sums)
    {
        if (count == 4 && Avx2.IsSupported && size % Vector256<short>.Count == 0)
        {
            DotProductsAvx2(weights, states, size, ref MemoryMarshal.GetReference(sums));
            return;
        }

        for (var i = 0; i < count; i++)
        {
            sums[i] = DotProduct(weights, states + (i * size), size);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static int DotProduct(sbyte* weights, short* state, int size)
    {
        var index = 0;
        var sum = 0;
        if (Avx2.IsSupported)
        {
            var total = Vector256<int>.Zero;
            for (; index <= size - Vector256<short>.Count; index += Vector256<short>.Count)
            {
                total += Avx2.MultiplyAddAdjacent(Avx2.ConvertToVector256Int16(weights + index), Vector256.Load(state + index));
            }

            sum = Vector256.Sum(total);
        }

        for (; index < size; index++)
        {
            sum += weights[index] * state[index];
        }

        return sum;
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static void DotProductsAvx2(sbyte* weights, short* states, int size, ref int sums)
    {
        var second = states + size;
        var third = second + size;
        var fourth = third + size;
        var sum1 = Vector256<int>.Zero;
        var sum2 = Vector256<int>.Zero;
        var sum3 = Vector256<int>.Zero;
        var sum4 = Vector256<int>.Zero;
        for (var i = 0; i < size; i += Vector256<short>.Count)
        {
            var row = Avx2.ConvertToVector256Int16(weights + i);
            sum1 += Avx2.MultiplyAddAdjacent(row, Vector256.Load(states + i));
            sum2 += Avx2.MultiplyAddAdjacent(row, Vector256.Load(second + i));
            sum3 += Avx2.MultiplyAddAdjacent(row, Vector256.Load(third + i));
            sum4 += Avx2.MultiplyAddAdjacent(row, Vector256.Load(fourth + i));
        }

        sums = Vector256.Sum(sum1);
        Unsafe.Add(ref sums, 1) = Vector256.Sum(sum2);
        Unsafe.Add(ref sums, 2) = Vector256.Sum(sum3);
        Unsafe.Add(ref sums, 3) = Vector256.Sum(sum4);
    }
}
