using LocalTranslate.Core.Languages;
using LocalTranslate.Core.Models;
using LocalTranslate.Infrastructure.Models;
using LocalTranslate.Infrastructure.Storage;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace LocalTranslate.Tests;

public sealed class ModelImporterTests : IDisposable
{
    private static readonly LanguagePair Pair = new("de", "es");
    private readonly TemporaryFolder _folder = new();
    private readonly TemporaryFolder _source = new();
    private readonly byte[] _weights = [.. Enumerable.Range(0, 3_000_000).Select(i => (byte)(i * 31))];
    private readonly AppPaths _paths;
    private readonly InstalledModelStore _store;
    private readonly ModelImporter _importer;

    public ModelImporterTests()
    {
        File.WriteAllText(Path.Combine(_source.Path, "config.json"), "{}");
        File.WriteAllBytes(Path.Combine(_source.Path, "weights_int8.onnx"), _weights);
        _paths = new AppPaths(_folder.Path);
        _store = OpenStore();
        _importer = new ModelImporter(_paths, _store, new FakeFolderReader(), NullLogger<ModelImporter>.Instance);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        _folder.Dispose();
        _source.Dispose();
    }

    private InstalledModelStore OpenStore() => new(_paths, NullLogger<InstalledModelStore>.Instance);

    private Task<ImportDraft> Copy(CancellationToken? token = null, IProgress<InstallProgress>? progress = null) =>
        _importer.CopyAsync(_importer.Read(_source.Path), progress, token ?? Token);

    private async Task<InstalledModel> Add(string? marker = null) => _importer.Add(await Copy(), new ImportDetails("My model", Pair, marker));

    private string[] Drafts() => Directory.Exists(_paths.Cache) ? Directory.GetDirectories(_paths.Cache) : [];

    [Fact]
    public async Task Add_CopiedModel_IsInstalledAndLeavesTheSourceAlone()
    {
        var added = await Add(">>es<<");
        Assert.Equal(_weights, await File.ReadAllBytesAsync(added.FilePath("onnx/weights.onnx"), Token));
        Assert.Equal(["config.json", "weights_int8.onnx"], Directory.GetFiles(_source.Path).Select(Path.GetFileName).Order());
        Assert.Empty(Drafts());

        var info = OpenStore().Find(Pair)!.Info;
        Assert.Equal((added.Info.Id, "My model", "mit", ">>es<<", true), (info.Id, info.Name, info.License, info.TargetMarker, info.IsImported));
        Assert.Equal(3_000_002, info.TotalSize);
    }

    [Fact]
    public async Task Add_SameModelTwice_Throws()
    {
        await Add();
        var draft = await Copy();
        Assert.Throws<ModelImportException>(() => _importer.Add(draft, new ImportDetails("Other name", Pair, null)));
        _importer.Add(draft, new ImportDetails("Other pair", new LanguagePair("de", "fr"), null));
        Assert.Equal(2, _store.GetAll().Count);
    }

    [Fact]
    public async Task Add_IncompleteFolderIsInTheWay_ReplacesIt()
    {
        var added = await Add();
        File.Delete(added.FilePath("installed.json"));
        _store.Refresh();
        Assert.Empty(_store.GetAll());

        await Add();
        Assert.Single(_store.GetAll());
    }

    [Fact]
    public async Task CopyAsync_Cancelled_LeavesNothingBehind()
    {
        using var cancel = new CancellationTokenSource();
        var progress = new ImmediateProgress(_ => cancel.Cancel());
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Copy(cancel.Token, progress));
        Assert.Empty(Drafts());
        Assert.Empty(_store.GetAll());
    }

    [Fact]
    public async Task CopyAsync_LargeFile_ReportsProgress()
    {
        var seen = new List<double>();
        await Copy(progress: new ImmediateProgress(p => seen.Add(p.Fraction)));
        Assert.Equal(seen.Order(), seen);
        Assert.Equal(1, seen[^1]);
        Assert.True(seen.Count > 2);
    }

    [Fact]
    public async Task Discard_CopiedModel_DeletesTheCopy()
    {
        var draft = await Copy();
        Assert.Single(Drafts());
        _importer.Discard(draft);
        Assert.Empty(Drafts());
    }

    [Fact]
    public async Task CopyAsync_ForgottenCopies_DeletesOnlyOldOnes()
    {
        var old = await Copy();
        var recent = await Copy();
        var download = Directory.CreateDirectory(Path.Combine(_paths.Cache, "opus-mt-en-tr")).FullName;
        Directory.SetCreationTimeUtc(old.Directory, DateTime.UtcNow.AddDays(-2));
        Directory.SetCreationTimeUtc(download, DateTime.UtcNow.AddDays(-2));

        var current = await Copy();
        Assert.Equal(new[] { recent.Directory, current.Directory, download }.Order(), Drafts().Order());
    }

    [Fact]
    public async Task Find_SeveralModelsForAPair_UsesTheNewestOrTheChosenOne()
    {
        var first = await Add(">>es<<");
        var second = await Add(">>es_MX<<");
        Assert.Equal(second.Info.Id, _store.Find(Pair)!.Info.Id);

        var changes = 0;
        _store.Changed += (_, _) => changes++;
        _store.Use(first.Info.Id);
        _store.Use("unknown");
        Assert.Equal(1, changes);
        Assert.Equal(first.Info.Id, _store.Find(Pair)!.Info.Id);
        Assert.Equal(first.Info.Id, OpenStore().Find(Pair)!.Info.Id);

        _store.Remove(first.Info.Id);
        Assert.Equal(second.Info.Id, _store.Find(Pair)!.Info.Id);
    }

    private sealed class ImmediateProgress(Action<InstallProgress> report) : IProgress<InstallProgress>
    {
        public void Report(InstallProgress value) => report(value);
    }
}
