using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using LocalTranslate.Core.Languages;
using LocalTranslate.Core.Localization;
using LocalTranslate.Core.Models;

namespace LocalTranslate.Engines.Onnx;

public sealed partial class MarianFolderReader : IModelFolderReader
{
    private const string ModelType = "marian";
    private const string NeededModelFiles =
        $"{MarianFiles.OnnxFolder}/{MarianFiles.Encoder}_quantized.onnx, {MarianFiles.OnnxFolder}/{MarianFiles.Decoder}_quantized.onnx";

    private static readonly string[] EightBitSuffixes = ["quantized", "int8", "uint8"];
    private static readonly string[] OtherFormats = ["pytorch_model.bin", "model.safetensors", "tf_model.h5", "model.bin", "model.npz"];

    public ImportableModel Read(string folder)
    {
        folder = Path.GetFullPath(folder);
        var files = FindFiles(folder);
        CheckConfig(folder);

        var name = ReadName(folder);
        var (sourceCodes, targetCodes) = ReadLanguageCodes(folder, name);
        var sources = Supported(sourceCodes);
        var targets = Supported(targetCodes);
        var targetOptions = FindTargets(folder, targets);
        return new ImportableModel
        {
            Folder = folder,
            Backend = OnnxMarianEngineFactory.BackendName,
            Name = name,
            License = ModelCard.ReadLicense(folder),
            Sources = sources.Length > 1 ? sources : Language.All,
            Targets = targetOptions,
            SuggestedSource = sources.Length == 1 ? sources[0] : null,
            SuggestedTarget = targets.Length == 1 && targetOptions.Any(t => t.Language == targets[0]) ? targets[0] : null,
            Files = files,
        };
    }

    public IReadOnlyList<string> ChooseFiles(string modelName, IReadOnlyCollection<string> paths)
    {
        if (LanguagesInName().Match(modelName) is { Success: true } pair)
        {
            Supported([pair.Groups[1].Value]);
            Supported([pair.Groups[2].Value]);
        }

        return ChooseFiles(paths);
    }

    private static string[] ChooseFiles(IReadOnlyCollection<string> paths)
    {
        var encoder = FindModelFile(paths, MarianFiles.Encoder);
        var decoder = FindModelFile(paths, MarianFiles.Decoder);
        if (encoder is null || decoder is null)
        {
            throw new ModelImportException(ExplainMissingModel(paths));
        }

        string[] required = [MarianFiles.Config, MarianFiles.SourcePieces, MarianFiles.Vocabulary];
        var missing = required.Except(paths).ToArray();
        if (missing.Length > 0)
        {
            throw new ModelImportException(Texts.Get("These files of the model are missing: {0}.", string.Join(", ", missing)));
        }

        string[] optional = [MarianFiles.TargetPieces, MarianFiles.TokenizerConfig, ModelCard.FileName];
        return [.. required, .. optional.Where(paths.Contains), encoder, decoder];
    }

    private static List<ImportFile> FindFiles(string folder)
    {
        var onnxFolder = Path.Combine(folder, MarianFiles.OnnxFolder);
        string[] paths =
        [
            .. Directory.EnumerateFiles(folder).Select(f => Path.GetFileName(f)),
            .. Directory.Exists(onnxFolder) ? Directory.EnumerateFiles(onnxFolder).Select(f => $"{MarianFiles.OnnxFolder}/{Path.GetFileName(f)}") : [],
        ];
        var chosen = ChooseFiles(paths);
        return
        [
            .. chosen[..^2]
                .Where(f => f is not (MarianFiles.TokenizerConfig or ModelCard.FileName))
                .Select(f => new ImportFile(f, Path.Combine(folder, f))),
            new ImportFile(MarianFiles.EncoderPath, Path.GetFullPath(Path.Combine(folder, chosen[^2]))),
            new ImportFile(MarianFiles.DecoderPath, Path.GetFullPath(Path.Combine(folder, chosen[^1]))),
        ];
    }

    private static string? FindModelFile(IReadOnlyCollection<string> paths, string name) =>
        EightBitSuffixes
            .SelectMany(suffix => new[] { $"{MarianFiles.OnnxFolder}/{name}_{suffix}.onnx", $"{name}_{suffix}.onnx" })
            .FirstOrDefault(paths.Contains);

    private static string ExplainMissingModel(IReadOnlyCollection<string> paths)
    {
        if (OtherFormats.FirstOrDefault(paths.Contains) is { } other)
        {
            return Texts.Get("The app cannot run this format ({0}). Look for the same model in ONNX format, for example by Xenova or onnx-community on huggingface.co.", other);
        }

        return paths.Any(p => p.EndsWith(".onnx", StringComparison.OrdinalIgnoreCase))
            ? Texts.Get("The 8-bit files the app needs are missing: {0}.", NeededModelFiles)
            : Texts.Get("There is no model here. The app needs {0}.", NeededModelFiles);
    }

    private static void CheckConfig(string folder)
    {
        var type = ReadText(folder, MarianFiles.Config, "model_type");
        if (type is not (null or ModelType))
        {
            throw new ModelImportException(Texts.Get("This is a model of the type “{0}”. The app can only run Marian models, such as OPUS-MT.", type));
        }

        try
        {
            MarianConfig.Load(Path.Combine(folder, MarianFiles.Config));
        }
        catch (Exception e) when (e is JsonException or InvalidDataException)
        {
            throw new ModelImportException(Texts.Get("{0} lacks values that the app needs.", MarianFiles.Config), e);
        }
    }

    private static string ReadName(string folder)
    {
        var name = ReadText(folder, MarianFiles.Config, "_name_or_path")?.Split('/', '\\').LastOrDefault(p => p.Trim(' ', '.').Length > 0);
        return name ?? new DirectoryInfo(folder).Name;
    }

    private static (string[] Sources, string[] Targets) ReadLanguageCodes(string folder, string name)
    {
        var source = ReadText(folder, MarianFiles.TokenizerConfig, "source_lang");
        var target = ReadText(folder, MarianFiles.TokenizerConfig, "target_lang");
        if (source is not null && target is not null)
        {
            return (Split(source), Split(target));
        }

        var pair = LanguagesInName().Match(name);
        return pair.Success && Language.Find(pair.Groups[1].Value) is { } from && Language.Find(pair.Groups[2].Value) is { } to
            ? ([from.Code], [to.Code])
            : ([], []);

        static string[] Split(string codes) => codes.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    private static Language[] Supported(string[] codes)
    {
        Language[] known = [.. codes.Select(Language.Find).OfType<Language>().Distinct()];
        if (known.Length == 0 && codes.Select(FindName).OfType<string>().FirstOrDefault() is { } name)
        {
            throw new ModelImportException(Texts.Get("This model is for {0}, which the app does not support yet.", name));
        }

        return known;
    }

    private static string? FindName(string code) => CultureInfo.GetCultures(CultureTypes.NeutralCultures)
        .FirstOrDefault(c => c.Name.Length > 0 && !c.Name.Contains('-') && (c.TwoLetterISOLanguageName == code || c.ThreeLetterISOLanguageName == code))
        ?.EnglishName;

    private static ImportTarget[] FindTargets(string folder, Language[] declared)
    {
        var markers = ReadMarkers(folder);
        if (markers.Length > 1)
        {
            ImportTarget[] marked =
            [
                .. from language in Language.All
                   let matching = markers.Where(m => Language.Find(m[2..^2]) == language).ToArray()
                   where matching.Length > 0
                   select new ImportTarget(language, [.. matching.OrderBy(m => m.Length).ThenBy(m => m, StringComparer.Ordinal)]),
            ];
            if (marked.Length > 0)
            {
                return marked;
            }

            if (declared.Length != 1)
            {
                throw new ModelImportException(Texts.Get("The app does not support any of the languages this model translates into yet."));
            }
        }

        return [.. (declared.Length > 1 ? declared : Language.All).Select(l => new ImportTarget(l, []))];
    }

    private static string[] ReadMarkers(string folder)
    {
        try
        {
            using var stream = File.OpenRead(Path.Combine(folder, MarianFiles.Vocabulary));
            return [.. JsonSerializer.Deserialize(stream, EngineJsonContext.Default.DictionaryStringInt32)?.Keys.Where(k => Marker().IsMatch(k)) ?? []];
        }
        catch (JsonException e)
        {
            throw new ModelImportException(Texts.Get("{0} cannot be read.", MarianFiles.Vocabulary), e);
        }
    }

    private static string? ReadText(string folder, string file, string property)
    {
        var path = Path.Combine(folder, file);
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            using var stream = File.OpenRead(path);
            using var document = JsonDocument.Parse(stream);
            return document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty(property, out var value)
                && value.ValueKind == JsonValueKind.String
                    ? value.GetString()
                    : null;
        }
        catch (JsonException e)
        {
            throw new ModelImportException(Texts.Get("{0} cannot be read.", file), e);
        }
    }

    [GeneratedRegex("-([A-Za-z]{2,3})-([A-Za-z]{2,3})$")]
    private static partial Regex LanguagesInName();

    [GeneratedRegex("^>>[^<>]+<<$")]
    private static partial Regex Marker();
}
