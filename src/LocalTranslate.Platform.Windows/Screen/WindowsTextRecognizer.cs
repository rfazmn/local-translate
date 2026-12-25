using System.Runtime.InteropServices.WindowsRuntime;
using LocalTranslate.Core.Platform;
using LocalTranslate.Core.Screen;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;

namespace LocalTranslate.Platform.Windows.Screen;

public sealed class WindowsTextRecognizer : ITextRecognizer
{
    private const double SmallTextScale = 2;

    public IReadOnlyList<string> Languages => [.. OcrEngine.AvailableRecognizerLanguages.Select(CodeOf).Distinct()];

    public async Task<IReadOnlyList<TextLine>> RecognizeAsync(ScreenImage image, string language, CancellationToken cancellationToken)
    {
        if (OcrEngine.AvailableRecognizerLanguages.FirstOrDefault(l => CodeOf(l) == language) is not { } available
            || OcrEngine.TryCreateFromLanguage(available) is not { } engine)
        {
            return [];
        }

        var scale = Math.Min(SmallTextScale, (double)OcrEngine.MaxImageDimension / Math.Max(image.Width, image.Height));
        var input = image.Resize(scale);
        using var bitmap = SoftwareBitmap.CreateCopyFromBuffer(input.Pixels.AsBuffer(), BitmapPixelFormat.Bgra8, input.Width, input.Height, BitmapAlphaMode.Ignore);
        var result = await engine.RecognizeAsync(bitmap).AsTask(cancellationToken).ConfigureAwait(false);
        return [.. result.Lines.Select(ToLine)];
    }

    private static TextLine ToLine(OcrLine line)
    {
        var left = line.Words.Min(w => w.BoundingRect.Left);
        var top = line.Words.Min(w => w.BoundingRect.Top);
        return new TextLine(line.Text, left, top, line.Words.Max(w => w.BoundingRect.Right) - left, line.Words.Max(w => w.BoundingRect.Bottom) - top);
    }

    private static string CodeOf(Language language) => language.LanguageTag.Split('-')[0];
}
