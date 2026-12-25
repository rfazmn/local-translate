using LocalTranslate.Core.Languages;
using LocalTranslate.Core.Models;
using LocalTranslate.Engines.Onnx;
using Xunit;

namespace LocalTranslate.Tests;

public sealed class MarianFolderReaderTests : IDisposable
{
    private const string Config = """
        "model_type": "marian", "d_model": 512, "decoder_layers": 6, "decoder_attention_heads": 8, "vocab_size": 3,
        "eos_token_id": 0, "pad_token_id": 2, "decoder_start_token_id": 2
        """;

    private readonly TemporaryFolder _folder = new();

    public MarianFolderReaderTests()
    {
        Write("config.json", $$"""{ "_name_or_path": "Helsinki-NLP/opus-mt-tr-en", {{Config}} }""");
        Write("tokenizer_config.json", """{ "source_lang": "tr", "target_lang": "en" }""");
        Write("vocab.json", """{ "</s>": 0, "<unk>": 1, "<pad>": 2 }""");
        Write("source.spm", "source");
        Write("target.spm", "target");
        Write("onnx/encoder_model_quantized.onnx", "encoder");
        Write("onnx/decoder_model_merged_quantized.onnx", "decoder");
    }

    public void Dispose() => _folder.Dispose();

    private void Write(string path, string content)
    {
        var target = Path.Combine(_folder.Path, path);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.WriteAllText(target, content);
    }

    private void Delete(string path) => File.Delete(Path.Combine(_folder.Path, path));

    private ImportableModel Read() => new MarianFolderReader().Read(_folder.Path);

    private string ReadProblem() => Assert.Throws<ModelImportException>(Read).Message;

    [Fact]
    public void Read_CompleteFolder_FillsInTheForm()
    {
        Write("README.md", "---\nlanguage:\n- tr\nlicense: apache-2.0\n---\n\nlicense: other");
        var model = Read();
        Assert.Equal(("opus-mt-tr-en", "apache-2.0", "tr", "en"), (model.Name, model.License, model.SuggestedSource?.Code, model.SuggestedTarget?.Code));
        Assert.Equal(Language.All.Count, model.Sources.Count);
        Assert.All(model.Targets, t => Assert.Empty(t.Markers));
        Assert.Equal(
            ["config.json", "source.spm", "vocab.json", "target.spm", "onnx/encoder_model_quantized.onnx", "onnx/decoder_model_merged_quantized.onnx"],
            model.Files.Select(f => f.Path));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("No front matter\nlicense: mit")]
    [InlineData("---\nbase_model: Helsinki-NLP/opus-mt-tr-en\n---\nlicense: mit")]
    [InlineData("---\nlicense:\n---")]
    public void Read_ReadmeStatesNoLicense_LeavesItOpen(string? readme)
    {
        if (readme is not null)
        {
            Write("README.md", readme);
        }

        Assert.Null(Read().License);
    }

    [Theory]
    [InlineData("tur", "eng", "tr", "en")]
    [InlineData("pt_BR", "deu", "pt", "de")]
    [InlineData("zle", "en", null, "en")]
    public void Read_OtherLanguageCodes_FindsTheLanguages(string source, string target, string? expectedSource, string? expectedTarget)
    {
        Write("tokenizer_config.json", $$"""{ "source_lang": "{{source}}", "target_lang": "{{target}}" }""");
        var model = Read();
        Assert.Equal((expectedSource, expectedTarget), (model.SuggestedSource?.Code, model.SuggestedTarget?.Code));
    }

    [Theory]
    [InlineData("Helsinki-NLP/opus-mt-tc-big-en-tr", "en", "tr")]
    [InlineData("/tmp/models/opus-mt-de-es/", "de", "es")]
    [InlineData("my-own-model", null, null)]
    public void Read_NoTokenizerConfig_UsesTheName(string name, string? expectedSource, string? expectedTarget)
    {
        Delete("tokenizer_config.json");
        Write("config.json", $$"""{ "_name_or_path": "{{name}}", {{Config}} }""");
        var model = Read();
        Assert.Equal((expectedSource, expectedTarget), (model.SuggestedSource?.Code, model.SuggestedTarget?.Code));
    }

    [Theory]
    [InlineData("")]
    [InlineData("\"_name_or_path\": \"./\",")]
    public void Read_ConfigHasNoName_UsesTheFolderName(string name)
    {
        Write("config.json", $$"""{ {{name}} {{Config}} }""");
        Assert.Equal(Path.GetFileName(_folder.Path), Read().Name);
    }

    [Fact]
    public void Read_SeveralTargetLanguages_OffersTheirMarkers()
    {
        Write("tokenizer_config.json", """{ "source_lang": "en", "target_lang": "fr+pt+pt_BR+ro" }""");
        Write("vocab.json", """{ "</s>": 0, "<unk>": 1, "<pad>": 2, ">>fr<<": 3, ">>pt_BR<<": 4, ">>pt<<": 5, ">>ro<<": 6 }""");
        var model = Read();
        Assert.Null(model.SuggestedTarget);
        Assert.Equal(["fr", "pt"], model.Targets.Select(t => t.Language.Code));
        Assert.Equal([">>pt<<", ">>pt_BR<<"], model.Targets[1].Markers);
    }

    [Fact]
    public void Read_SeveralSourceLanguages_OffersOnlyThose()
    {
        Write("tokenizer_config.json", """{ "source_lang": "fr+fr_BE+es+ro", "target_lang": "en" }""");
        var model = Read();
        Assert.Null(model.SuggestedSource);
        Assert.Equal(["fr", "es"], model.Sources.Select(l => l.Code));
    }

    [Theory]
    [InlineData("int8", "onnx/")]
    [InlineData("uint8", "onnx/")]
    [InlineData("quantized", "")]
    public void Read_OtherFileNames_StoresThemUnderTheUsualNames(string suffix, string place)
    {
        Directory.Delete(Path.Combine(_folder.Path, "onnx"), recursive: true);
        Write($"{place}encoder_model_{suffix}.onnx", "encoder");
        Write($"{place}decoder_model_merged_{suffix}.onnx", "decoder");
        var files = Read().Files.Where(f => f.Path.EndsWith(".onnx", StringComparison.Ordinal)).ToArray();
        Assert.Equal(["onnx/encoder_model_quantized.onnx", "onnx/decoder_model_merged_quantized.onnx"], files.Select(f => f.Path));
        Assert.Equal(["encoder", "decoder"], files.Select(f => File.ReadAllText(f.SourcePath)));
    }

    [Fact]
    public void Read_PyTorchFiles_ExplainsTheFormat()
    {
        Directory.Delete(Path.Combine(_folder.Path, "onnx"), recursive: true);
        Write("pytorch_model.bin", "weights");
        Assert.Contains("ONNX", ReadProblem(), StringComparison.Ordinal);
        Assert.Contains("pytorch_model.bin", ReadProblem(), StringComparison.Ordinal);
    }

    [Fact]
    public void Read_OnlyFullSizeModel_NamesTheNeededFiles()
    {
        Directory.Delete(Path.Combine(_folder.Path, "onnx"), recursive: true);
        Assert.StartsWith("There is no model", ReadProblem(), StringComparison.Ordinal);
        Write("onnx/encoder_model.onnx", "encoder");
        Write("onnx/decoder_model_merged.onnx", "decoder");
        Assert.Contains("encoder_model_quantized.onnx", ReadProblem(), StringComparison.Ordinal);
    }

    [Fact]
    public void Read_FilesAreMissing_NamesThem()
    {
        Delete("vocab.json");
        Delete("source.spm");
        Assert.Contains("source.spm, vocab.json", ReadProblem(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("config.json", "not json", "config.json")]
    [InlineData("config.json", "[]", "config.json")]
    [InlineData("config.json", "{ \"model_type\": \"marian\" }", "config.json")]
    [InlineData("config.json", "{ \"model_type\": \"m2m_100\" }", "m2m_100")]
    [InlineData("vocab.json", "{ \"a\": \"b\" }", "vocab.json")]
    [InlineData("tokenizer_config.json", "{", "tokenizer_config.json")]
    [InlineData("tokenizer_config.json", "{ \"source_lang\": \"ja\", \"target_lang\": \"en\" }", "Japanese")]
    [InlineData("tokenizer_config.json", "{ \"source_lang\": \"en\", \"target_lang\": \"ell\" }", "Greek")]
    public void Read_UnusableFile_NamesTheProblem(string file, string content, string expected)
    {
        Write(file, content);
        Assert.Contains(expected, ReadProblem(), StringComparison.Ordinal);
    }

    [Fact]
    public void Read_OnlyUnsupportedMarkers_Throws()
    {
        Write("tokenizer_config.json", """{ "source_lang": "en", "target_lang": "gmq" }""");
        Write("vocab.json", """{ "</s>": 0, "<unk>": 1, "<pad>": 2, ">>isl<<": 3, ">>fao<<": 4 }""");
        Assert.Contains("does not support any", ReadProblem(), StringComparison.Ordinal);
    }

    [Fact]
    public void ChooseFiles_RepositoryWithManyVersions_TakesTheNeededOnes()
    {
        string[] paths = ["README.md", "config.json", "source.spm", "vocab.json", "tokenizer.json", "onnx/encoder_model.onnx", "onnx/encoder_model_int8.onnx",
            "onnx/encoder_model_quantized.onnx", "onnx/decoder_model_quantized.onnx", "onnx/decoder_model_merged_quantized.onnx"];
        Assert.Equal(
            ["config.json", "source.spm", "vocab.json", "README.md", "onnx/encoder_model_quantized.onnx", "onnx/decoder_model_merged_quantized.onnx"],
            new MarianFolderReader().ChooseFiles("Xenova/opus-mt-en-tr", paths));
    }

    [Theory]
    [InlineData("a/opus-mt-en-xh", "Xhosa")]
    [InlineData("a/opus-mt-en-tr", "There is no model here")]
    public void ChooseFiles_NotUsable_ExplainsWhy(string name, string expected) => Assert.Contains(
        expected, Assert.Throws<ModelImportException>(() => new MarianFolderReader().ChooseFiles(name, ["README.md"])).Message, StringComparison.Ordinal);
}
