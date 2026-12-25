using System.Numerics.Tensors;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

namespace LocalTranslate.Engines.Onnx;

internal sealed class BeamSearch(int width, int endToken, int padToken)
{
    private readonly record struct Candidate(float Score, int Beam, int Token);

    private readonly record struct Beam(int[] Tokens, float Score);

    private readonly List<(int[] Tokens, float Score)> _finished = [];
    private readonly Candidate[] _top = new Candidate[2 * width];
    private int _topCount;
    private List<Beam> _live = [new Beam([], 0)];
    private float[] _scratch = [];

    public int[] ParentRows { get; private set; } = [];

    public int[] LastTokens => [.. _live.Select(b => b.Tokens[^1])];

    public bool IsDone { get; private set; }

    public void Advance(ReadOnlySpan<float> logits, int vocabularySize)
    {
        if (_scratch.Length < vocabularySize)
        {
            _scratch = new float[vocabularySize];
        }

        _topCount = 0;
        for (var beam = 0; beam < _live.Count; beam++)
        {
            var row = logits.Slice(beam * vocabularySize, vocabularySize);
            Collect(row, beam, _live[beam].Score - LogSumExp(row));
        }

        var next = new List<Beam>(width);
        var parents = new List<int>(width);
        foreach (var candidate in _top.AsSpan(0, _topCount))
        {
            if (next.Count + _finished.Count >= width)
            {
                break;
            }

            var tokens = _live[candidate.Beam].Tokens;
            if (candidate.Token == endToken)
            {
                _finished.Add((tokens, candidate.Score / (tokens.Length + 1)));
            }
            else
            {
                next.Add(new Beam([.. tokens, candidate.Token], candidate.Score));
                parents.Add(candidate.Beam);
            }
        }

        _live = next;
        ParentRows = [.. parents];
        IsDone = _live.Count == 0;
    }

    public IReadOnlyList<(int[] Tokens, float Score)> All() =>
        [.. _finished.OrderByDescending(f => f.Score)];

    public int[] Best() => _finished.Count > 0
        ? _finished.MaxBy(f => f.Score).Tokens
        : _live.MaxBy(b => b.Score).Tokens ?? [];

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private void Collect(ReadOnlySpan<float> row, int beam, float offset)
    {
        ref var values = ref MemoryMarshal.GetReference(row);
        var minimum = Minimum(offset);
        var token = 0;
        if (Vector256.IsHardwareAccelerated)
        {
            for (; token <= row.Length - Vector256<float>.Count; token += Vector256<float>.Count)
            {
                var block = Vector256.LoadUnsafe(ref values, (nuint)token);
                if (!Vector256.GreaterThanAny(block, Vector256.Create(minimum)))
                {
                    continue;
                }

                for (var i = token; i < token + Vector256<float>.Count; i++)
                {
                    minimum = Consider(row[i], i, beam, offset, minimum);
                }
            }
        }

        for (; token < row.Length; token++)
        {
            minimum = Consider(row[token], token, beam, offset, minimum);
        }
    }

    private float Minimum(float offset) => _topCount == _top.Length ? _top[^1].Score - offset : float.NegativeInfinity;

    private float Consider(float value, int token, int beam, float offset, float minimum)
    {
        if (!(value > minimum) || token == padToken)
        {
            return minimum;
        }

        var candidate = new Candidate(value + offset, beam, token);
        var index = _topCount < _top.Length ? _topCount++ : _top.Length - 1;
        while (index > 0 && _top[index - 1].Score < candidate.Score)
        {
            _top[index] = _top[index - 1];
            index--;
        }

        _top[index] = candidate;
        return Minimum(offset);
    }

    private float LogSumExp(ReadOnlySpan<float> values)
    {
        var max = TensorPrimitives.Max(values);
        var shifted = _scratch.AsSpan(0, values.Length);
        TensorPrimitives.Subtract(values, max, shifted);
        TensorPrimitives.Exp(shifted, shifted);
        return max + MathF.Log(TensorPrimitives.Sum(shifted));
    }
}
