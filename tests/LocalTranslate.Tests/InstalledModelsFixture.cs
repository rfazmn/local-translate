using LocalTranslate.Core.Settings;
using LocalTranslate.Core.Translation;
using LocalTranslate.Engines.Onnx;
using LocalTranslate.Infrastructure.Models;
using LocalTranslate.Infrastructure.Storage;
using Microsoft.Extensions.Logging.Abstractions;

namespace LocalTranslate.Tests;

public sealed class InstalledModelsFixture : IDisposable
{
    public InstalledModelStore Store { get; } = new(new AppPaths(), NullLogger<InstalledModelStore>.Instance);

    public TranslationService Translator { get; }

    public InstalledModelsFixture() => Translator = new TranslationService(
        Store, new MemorySettings(new AppSettings()), [new OnnxMarianEngineFactory()], NullLogger<TranslationService>.Instance);

    public void Dispose() => Translator.Dispose();
}
