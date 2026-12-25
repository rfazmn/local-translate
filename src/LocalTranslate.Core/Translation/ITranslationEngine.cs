namespace LocalTranslate.Core.Translation;

public interface ITranslationEngine : IDisposable
{
    Task<string> TranslateAsync(string sentence, CancellationToken cancellationToken);
    Task<IReadOnlyList<RankedText>> GetAlternativesAsync(string text, int count, CancellationToken cancellationToken);
}
