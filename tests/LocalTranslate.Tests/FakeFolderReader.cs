using LocalTranslate.Core.Languages;
using LocalTranslate.Core.Models;

namespace LocalTranslate.Tests;

internal sealed class FakeFolderReader : IModelFolderReader
{
    public IReadOnlyList<string> ChooseFiles(string modelName, IReadOnlyCollection<string> paths) =>
        paths.Contains("weights_int8.onnx") ? ["config.json", "weights_int8.onnx"] : throw new ModelImportException("No 8-bit files.");

    public ImportableModel Read(string folder) => new()
    {
        Folder = folder,
        Backend = "fake",
        Name = "Fake",
        License = "mit",
        Sources = Language.All,
        Targets = [.. Language.All.Select(l => new ImportTarget(l, []))],
        Files = [new ImportFile("config.json", Path.Combine(folder, "config.json")), new ImportFile("onnx/weights.onnx", Path.Combine(folder, "weights_int8.onnx"))],
    };
}
