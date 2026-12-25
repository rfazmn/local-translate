using System.Text.Json;
using LocalTranslate.Core.Languages;
using LocalTranslate.Core.Models;
using LocalTranslate.Core.Settings;
using LocalTranslate.Core.Translation;
using LocalTranslate.Engines.Onnx;
using LocalTranslate.Infrastructure.Models;
using LocalTranslate.Infrastructure.Storage;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace LocalTranslate.Tests;

public class InstalledModelTests
{
    private static InstalledModel RequireModel(string source, string target)
    {
        var store = new InstalledModelStore(new AppPaths(), NullLogger<InstalledModelStore>.Instance);
        var pair = new LanguagePair(source, target);
        var model = store.GetAll().FirstOrDefault(m => !m.Info.IsImported && m.Info.Pair == pair);
        Assert.SkipWhen(model is null, $"The {source}-{target} model is not installed.");
        return model;
    }

    public static TheoryData<string> CatalogIds => [.. new EmbeddedModelCatalog().Models.Select(m => m.Id)];

    [Theory]
    [MemberData(nameof(CatalogIds))]
    public void Encode_ReferenceTexts_MatchesSentencePiece(string id)
    {
        var pair = new EmbeddedModelCatalog().Models.Single(m => m.Id == id).Pair;
        var folder = RequireModel(pair.Source, pair.Target).Directory;
        var tokenizer = MarianTokenizer.Load(Path.Combine(folder, "source.spm"), Path.Combine(folder, "vocab.json"));
        var end = MarianConfig.Load(Path.Combine(folder, "config.json")).EndToken;

        using var reference = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data", "reference-tokens.json")));
        foreach (var item in reference.RootElement.GetProperty(id).EnumerateArray())
        {
            var expected = item.GetProperty("ids").EnumerateArray().Select(i => i.GetInt32());
            Assert.Equal(expected, [.. tokenizer.Encode(item.GetProperty("text").GetString()!), end]);
        }
    }

    [Theory]
    [InlineData("en", "tr", "I know Tom didn't want to eat that.", "Tom'un bunu yemek istemediğini biliyorum.")]
    [InlineData("en", "tr", "On Sundays, we would get up early and go fishing.", "Pazar günleri erkenden kalkıp balık tutmaya giderdik.")]
    [InlineData("tr", "en", "Merhaba dünya!", "Hello, world!")]
    [InlineData("en", "de", "The weather is nice today.", "Das Wetter ist heute schön.")]
    [InlineData("de", "en", "Das Wetter ist heute schön.", "The weather is nice today.")]
    [InlineData("en", "fr", "The weather is nice today.", "Le temps est beau aujourd'hui.")]
    [InlineData("fr", "en", "Il fait beau aujourd'hui.", "It's beautiful today.")]
    [InlineData("en", "es", "The weather is nice today.", "El tiempo es bueno hoy.")]
    [InlineData("es", "en", "Hoy hace buen tiempo.", "Good weather today.")]
    [InlineData("en", "it", "The weather is nice today.", "Il tempo è bello oggi.")]
    [InlineData("it", "en", "Oggi il tempo è bello.", "Today's weather is good.")]
    [InlineData("en", "pt", "The weather is nice today.", "O tempo está bom hoje.")]
    [InlineData("pt", "en", "O tempo está bom hoje.", "The weather's fine today.")]
    [InlineData("en", "nl", "The weather is nice today.", "Het weer is mooi vandaag.")]
    [InlineData("nl", "en", "Het weer is mooi vandaag.", "The weather's nice today.")]
    [InlineData("en", "ru", "The weather is nice today.", "Сегодня хорошая погода.")]
    [InlineData("ru", "en", "Сегодня хорошая погода.", "It's good weather today.")]
    [InlineData("en", "sv", "The weather is nice today.", "Vädret är fint idag.")]
    [InlineData("sv", "en", "Vädret är fint idag.", "The weather is nice today.")]
    [InlineData("en", "da", "The weather is nice today.", "Vejret er dejligt i dag.")]
    [InlineData("da", "en", "Vejret er dejligt i dag.", "The weather is nice today.")]
    [InlineData("en", "fi", "The weather is nice today.", "Tänään on mukava sää.")]
    [InlineData("fi", "en", "Sää on tänään kaunis.", "The weather is beautiful today.")]
    [InlineData("en", "cs", "The weather is nice today.", "Dnes je pěkné počasí.")]
    [InlineData("cs", "en", "Dnes je hezké počasí.", "It's nice weather today.")]
    [InlineData("en", "hu", "The weather is nice today.", "Szép az idő ma.")]
    [InlineData("hu", "en", "Ma szép idő van.", "It's a nice day.")]
    [InlineData("en", "uk", "The weather is nice today.", "Сьогодні гарна погода.")]
    [InlineData("uk", "en", "Сьогодні гарна погода.", "The weather is nice today.")]
    [InlineData("en", "id", "The weather is nice today.", "Cuacanya bagus hari ini.")]
    [InlineData("id", "en", "Cuacanya bagus hari ini.", "The weather is nice today.")]
    public async Task TranslateAsync_ReferenceText_ReturnsExpectedTranslation(string source, string target, string text, string expected)
    {
        using var engine = new OnnxMarianEngineFactory().Create(RequireModel(source, target));
        Assert.Equal(expected, await engine.TranslateAsync(text, TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("output.bin")]
    [InlineData("decoder.data")]
    [InlineData("encoder.onnx")]
    public async Task Create_OptimizedFileWasDamaged_BuildsItAgain(string fileName)
    {
        using var folder = new TemporaryFolder();
        var (manifest, source) = RequireModel("tr", "en");
        foreach (var file in manifest.Model.Files)
        {
            var target = Path.Combine(folder.Path, file.Path);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(Path.Combine(source, file.Path), target);
        }

        var model = new InstalledModel(manifest, folder.Path);
        new OnnxMarianEngineFactory().Create(model).Dispose();
        var optimized = Assert.Single(Directory.GetFiles(folder.Path, fileName, SearchOption.AllDirectories));
        using (var stream = File.OpenWrite(optimized))
        {
            stream.SetLength(stream.Length / 2);
        }

        using var engine = new OnnxMarianEngineFactory().Create(model);
        Assert.Equal("Hello, world!", await engine.TranslateAsync("Merhaba dünya!", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Import_FolderOfARealModel_CanBeTestedAndUsed()
    {
        var source = RequireModel("tr", "en").Directory;
        using var folder = new TemporaryFolder();
        var paths = new AppPaths(folder.Path);
        var store = new InstalledModelStore(paths, NullLogger<InstalledModelStore>.Instance);
        var importer = new ModelImporter(paths, store, new MarianFolderReader(), NullLogger<ModelImporter>.Instance);
        using var service = new TranslationService(store, new MemorySettings(new AppSettings()), [new OnnxMarianEngineFactory()],
            NullLogger<TranslationService>.Instance);

        var model = importer.Read(source);
        var details = new ImportDetails(model.Name, new LanguagePair(model.SuggestedSource!.Code, model.SuggestedTarget!.Code), null);
        var draft = await importer.CopyAsync(model, null, TestContext.Current.CancellationToken);
        Assert.Equal("Hello, world!", await service.TestAsync(draft.Describe(details), "Merhaba dünya!", TestContext.Current.CancellationToken));

        importer.Add(draft, details);
        var result = await service.TranslateAsync("Merhaba dünya!", new LanguagePair("tr", "en"), TestContext.Current.CancellationToken);
        Assert.Equal("Hello, world!", result.Text);
    }

    [Fact]
    public async Task TranslateAsync_Cancelled_Throws()
    {
        using var engine = new OnnxMarianEngineFactory().Create(RequireModel("tr", "en"));
        using var cancel = new CancellationTokenSource(TimeSpan.FromMilliseconds(30));
        var text = string.Concat(Enumerable.Repeat("Komisyon nihai raporunu gelecek hafta yayımlayacak, ", 8));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => engine.TranslateAsync(text, cancel.Token));
    }
}
