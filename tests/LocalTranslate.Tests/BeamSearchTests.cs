using LocalTranslate.Engines.Onnx;
using Xunit;

namespace LocalTranslate.Tests;

public class BeamSearchTests
{
    private const int End = 0;
    private const int Pad = 3;
    private const int Vocabulary = 4;

    private static float[] Rows(params float[][] probabilities) =>
        [.. probabilities.SelectMany(row => row.Select(p => MathF.Log(p)))];

    [Fact]
    public void Advance_GreedyChoiceIsWorse_FindsBetterSentence()
    {
        var search = new BeamSearch(2, End, Pad);
        search.Advance(Rows([0.05f, 0.5f, 0.4f, 0.05f]), Vocabulary);
        Assert.Equal([1, 2], search.LastTokens);
        search.Advance(Rows([0.3f, 0.35f, 0.3f, 0.05f], [0.97f, 0.01f, 0.01f, 0.01f]), Vocabulary);
        while (!search.IsDone)
        {
            search.Advance(Rows([0.9f, 0.05f, 0.04f, 0.01f], [0.9f, 0.05f, 0.04f, 0.01f]), Vocabulary);
        }

        Assert.Equal([2], search.Best());
    }

    [Fact]
    public void Advance_PaddingIsMostLikely_SkipsIt()
    {
        var search = new BeamSearch(1, End, Pad);
        search.Advance(Rows([0.01f, 0.02f, 0.01f, 0.96f]), Vocabulary);
        Assert.Equal([1], search.LastTokens);
    }

    [Fact]
    public void Advance_BeamsShareAParent_ReportsParentRows()
    {
        var search = new BeamSearch(2, End, Pad);
        search.Advance(Rows([0.01f, 0.5f, 0.48f, 0.01f]), Vocabulary);
        search.Advance(Rows([0.25f, 0.25f, 0.25f, 0.25f], [0.01f, 0.5f, 0.48f, 0.01f]), Vocabulary);
        Assert.Equal([1, 1], search.ParentRows);
    }
}
