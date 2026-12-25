using LocalTranslate.Core.Platform;
using LocalTranslate.Core.Screen;

namespace LocalTranslate.Tests;

internal sealed class FakeTextRecognizer(params (string Language, string Text)[] results) : ITextRecognizer
{
    public List<string> Asked { get; } = [];

    public IReadOnlyList<string> Languages => [.. results.Select(r => r.Language)];

    public Task<IReadOnlyList<TextLine>> RecognizeAsync(ScreenImage image, string language, CancellationToken cancellationToken)
    {
        Asked.Add(language);
        var text = results.Single(r => r.Language == language).Text;
        return Task.FromResult<IReadOnlyList<TextLine>>(text.Length == 0 ? [] : [new TextLine(text, 0, 0, 100, 10)]);
    }
}
