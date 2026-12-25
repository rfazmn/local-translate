using LocalTranslate.Core.Languages;
using LocalTranslate.Core.Models;
using LocalTranslate.Core.Translation;

namespace LocalTranslate.Tests;

internal sealed class FakeEngineFactory : ITranslationEngineFactory
{
    public int Created;
    public int Disposed;
    public Func<string, string> Translate = s => s.ToUpperInvariant();
    public Func<LanguagePair, string, string>? TranslateWith;
    public Func<LanguagePair, string, RankedText[]> Alternatives = (_, _) => [];
    public string Backend => "fake";
    public ITranslationEngine Create(InstalledModel model)
    {
        Interlocked.Increment(ref Created);
        return new Engine(this, model.Info.Pair);
    }

    private sealed class Engine(FakeEngineFactory owner, LanguagePair pair) : ITranslationEngine
    {
        public Task<string> TranslateAsync(string sentence, CancellationToken cancellationToken) =>
            Task.FromResult(owner.TranslateWith?.Invoke(pair, sentence) ?? owner.Translate(sentence));

        public Task<IReadOnlyList<RankedText>> GetAlternativesAsync(string text, int count, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<RankedText>>([.. owner.Alternatives(pair, text).Take(count)]);

        public void Dispose() => Interlocked.Increment(ref owner.Disposed);
    }
}
