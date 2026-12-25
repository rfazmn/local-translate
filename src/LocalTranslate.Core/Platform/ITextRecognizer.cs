using LocalTranslate.Core.Screen;

namespace LocalTranslate.Core.Platform;

public interface ITextRecognizer
{
    IReadOnlyList<string> Languages { get; }

    Task<IReadOnlyList<TextLine>> RecognizeAsync(ScreenImage image, string language, CancellationToken cancellationToken);
}
