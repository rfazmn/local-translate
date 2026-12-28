using System.Net;
using System.Net.Http.Headers;
using LocalTranslate.Core.Models;
using LocalTranslate.Infrastructure.Models;
using LocalTranslate.Infrastructure.Storage;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace LocalTranslate.Tests;

public sealed class ModelInstallerTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();
    private readonly byte[] _small = "{}"u8.ToArray();
    private readonly byte[] _large = [.. Enumerable.Range(0, 400_000).Select(i => (byte)(i * 31))];
    private readonly CatalogModel _model;
    private readonly AppPaths _paths;
    private readonly InstalledModelStore _store;
    private readonly FakeServer _server = new();

    public ModelInstallerTests()
    {
        _model = Fake.Model("en", "tr", ("config.json", _small), ("onnx/weights.onnx", _large));
        _paths = new AppPaths(_folder.Path);
        _store = new InstalledModelStore(_paths, NullLogger<InstalledModelStore>.Instance);
        _server.Files["config.json"] = _small;
        _server.Files["onnx/weights.onnx"] = _large;
    }

    public void Dispose() => _folder.Dispose();

    private ModelInstaller Installer => new(new HttpClient(_server), _paths, _store, NullLogger<ModelInstaller>.Instance) { RetryDelay = TimeSpan.Zero };

    private Task<InstalledModel> Install(CancellationToken? token = null) =>
        Installer.InstallAsync(_model, LicenseConsent.For(_model), null, token ?? TestContext.Current.CancellationToken);

    [Fact]
    public async Task InstallAsync_ValidFiles_RegistersModel()
    {
        var installed = await Install();
        Assert.Equal(_large, await File.ReadAllBytesAsync(installed.FilePath("onnx/weights.onnx"), TestContext.Current.CancellationToken));
        Assert.Equal(_model.Id, Assert.Single(_store.GetAll()).Info.Id);
        Assert.Equal("MIT", _store.GetAll()[0].Manifest.Consent.License);
        Assert.Equal(0, Installer.GetPartialSize(_model));
        Assert.All(_server.Requests, r => Assert.Contains(_model.Revision, r.Url));

        Assert.NotNull(new InstalledModelStore(_paths, NullLogger<InstalledModelStore>.Instance).Find(_model.Pair));
    }

    [Fact]
    public async Task GetDiskSize_ExtraFilesInFolder_CountsThem()
    {
        var installed = await Install();
        var before = installed.GetDiskSize();
        Assert.True(before >= _model.TotalSize);
        await File.WriteAllBytesAsync(Path.Combine(installed.Directory, "extra.bin"), new byte[1000], TestContext.Current.CancellationToken);
        Assert.Equal(before + 1000, installed.GetDiskSize());

        Directory.Delete(installed.Directory, recursive: true);
        Assert.Equal(_model.TotalSize, installed.GetDiskSize());
    }

    [Fact]
    public async Task InstallAsync_UpdateAddsFile_DownloadsOnlyThatFile()
    {
        await Install();
        _server.Requests.Clear();
        byte[] added = [1, 2, 3];
        _server.Files["target.spm"] = added;
        var update = Fake.Model("en", "tr", ("config.json", _small), ("onnx/weights.onnx", _large), ("target.spm", added));
        Assert.False(_store.GetAll()[0].Info.HasSameFiles(update));

        var released = 0;
        var installer = new ModelInstaller(new HttpClient(_server), _paths, _store, NullLogger<ModelInstaller>.Instance)
        {
            BeforeReplace = () => Task.FromResult(released++),
        };
        await installer.InstallAsync(update, LicenseConsent.For(update), null, TestContext.Current.CancellationToken);

        Assert.EndsWith("target.spm", Assert.Single(_server.Requests).Url, StringComparison.Ordinal);
        Assert.Equal(1, released);
        Assert.True(Assert.Single(_store.GetAll()).Info.HasSameFiles(update));
    }

    [Fact]
    public async Task InstallAsync_FileOfAnotherModel_IsCopiedInsteadOfDownloaded()
    {
        await Install();
        _server.Requests.Clear();
        byte[] own = [4, 5, 6];
        _server.Files["own.bin"] = own;
        var other = Fake.Model("en", "de", ("onnx/weights.onnx", _large), ("own.bin", own));
        var installed = await Installer.InstallAsync(other, LicenseConsent.For(other), null, TestContext.Current.CancellationToken);

        Assert.EndsWith("own.bin", Assert.Single(_server.Requests).Url, StringComparison.Ordinal);
        Assert.Equal(_large, await File.ReadAllBytesAsync(installed.FilePath("onnx/weights.onnx"), TestContext.Current.CancellationToken));
        Assert.Equal(2, _store.GetAll().Count);
    }

    [Fact]
    public async Task InstallAsync_StoreForVoices_KeepsThemApartFromModels()
    {
        var voices = new InstalledModelStore(_paths.Voices, NullLogger<InstalledModelStore>.Instance);
        var installer = new ModelInstaller(new HttpClient(_server), _paths, voices, NullLogger<ModelInstaller>.Instance);
        var installed = await installer.InstallAsync(_model, LicenseConsent.For(_model), null, TestContext.Current.CancellationToken);
        Assert.StartsWith(_paths.Voices, installed.Directory, StringComparison.Ordinal);
        Assert.Single(voices.GetAll());
        Assert.Empty(_store.GetAll());
    }

    [Fact]
    public async Task InstallAsync_Update_KeepsTheChoiceBetweenModels()
    {
        var before = (await Install()).Manifest.UsedSince;
        var update = Fake.Model("en", "tr", ("config.json", _small));
        var installed = await Installer.InstallAsync(update, LicenseConsent.For(update), null, TestContext.Current.CancellationToken);
        Assert.Equal(before, installed.Manifest.UsedSince);
        Assert.True(installed.Manifest.InstalledAt > before);
    }

    [Fact]
    public async Task InstallAsync_OldFilesCannotBeDeleted_StillInstalls()
    {
        var installed = await Install();
        var update = Fake.Model("en", "tr", ("config.json", _small));
        File.SetAttributes(installed.FilePath("onnx/weights.onnx"), FileAttributes.ReadOnly);

        await Installer.InstallAsync(update, LicenseConsent.For(update), null, TestContext.Current.CancellationToken);
        Assert.True(Assert.Single(_store.GetAll()).Info.HasSameFiles(update));

        var left = Assert.Single(Directory.GetDirectories(_paths.Cache, "old-*"));
        File.SetAttributes(Path.Combine(left, "onnx", "weights.onnx"), FileAttributes.Normal);
        await Install();
        Assert.Empty(Directory.GetDirectories(_paths.Cache, "old-*"));
    }

    [Fact]
    public async Task InstallAsync_InstalledFileWasDamaged_DownloadsItAgain()
    {
        var installed = await Install();
        var damaged = (byte[])_large.Clone();
        damaged[99] ^= 1;
        await File.WriteAllBytesAsync(installed.FilePath("onnx/weights.onnx"), damaged, TestContext.Current.CancellationToken);
        _server.Requests.Clear();

        await Install();
        Assert.Single(_server.Requests);
        Assert.Equal(_large, await File.ReadAllBytesAsync(installed.FilePath("onnx/weights.onnx"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task InstallAsync_ConnectionBreaks_Resumes()
    {
        _server.BreakOnceAfter = 150_000;
        await Install();
        var ranged = Assert.Single(_server.Requests, r => r.From is not null);
        Assert.InRange(ranged.From!.Value, 1, 150_000);
        Assert.Single(_store.GetAll());
    }

    [Fact]
    public async Task InstallAsync_CalledAfterCancel_Resumes()
    {
        using var cancel = new CancellationTokenSource();
        _server.BreakOnceAfter = 150_000;
        _server.OnBreak = cancel.Cancel;
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Install(cancel.Token));
        Assert.True(Installer.GetPartialSize(_model) > _small.Length);
        Assert.Empty(_store.GetAll());

        await Install();
        Assert.Contains(_server.Requests, r => r.From > 0);
        Assert.Single(_store.GetAll());
    }

    [Fact]
    public async Task InstallAsync_ServerIgnoresRanges_StartsOver()
    {
        _server.BreakOnceAfter = 150_000;
        _server.SupportsRanges = false;
        await Install();
        Assert.Single(_store.GetAll());
    }

    [Fact]
    public async Task InstallAsync_FileWasChanged_RejectsItAndRecovers()
    {
        var tampered = (byte[])_large.Clone();
        tampered[1234] ^= 1;
        _server.Files["onnx/weights.onnx"] = tampered;
        await Assert.ThrowsAsync<ModelIntegrityException>(() => Install());
        Assert.Empty(_store.GetAll());
        Assert.False(Directory.Exists(Path.Combine(_paths.Models, _model.Id)));

        _server.Files["onnx/weights.onnx"] = _large;
        await Install();
        Assert.Single(_store.GetAll());
    }

    [Fact]
    public async Task InstallAsync_FileIsTooLarge_Throws()
    {
        _server.Files["onnx/weights.onnx"] = [.. _large, 1];
        await Assert.ThrowsAsync<ModelIntegrityException>(() => Install());
    }

    [Fact]
    public async Task InstallAsync_FileIsMissing_DoesNotRetry()
    {
        _server.Files.Remove("config.json");
        await Assert.ThrowsAsync<HttpRequestException>(() => Install());
        Assert.Single(_server.Requests);
    }

    [Fact]
    public async Task InstallAsync_ConsentForAnotherModel_Throws()
    {
        var consent = new LicenseConsent("another-model", "MIT", DateTimeOffset.UtcNow);
        await Assert.ThrowsAsync<ArgumentException>(() => Installer.InstallAsync(_model, consent, null, TestContext.Current.CancellationToken));
        Assert.Empty(_server.Requests);
    }

    [Fact]
    public async Task InstallAsync_PathOutsideModelFolder_Throws()
    {
        var model = Fake.Model("en", "tr", ("../../escape.txt", _small));
        await Assert.ThrowsAsync<ModelIntegrityException>(() =>
            Installer.InstallAsync(model, LicenseConsent.For(model), null, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Remove_InstalledModel_DeletesFiles()
    {
        var installed = await Install();
        _store.Remove(_model.Id);
        Assert.Empty(_store.GetAll());
        Assert.False(Directory.Exists(installed.Directory));
    }

    [Fact]
    public async Task InstallAsync_InstalledModelIsDamaged_RepairsIt()
    {
        var installed = await Install();
        await File.WriteAllTextAsync(installed.FilePath("config.json"), "changed size", TestContext.Current.CancellationToken);
        Assert.Empty(new InstalledModelStore(_paths, NullLogger<InstalledModelStore>.Instance).GetAll());

        await Install();
        Assert.Single(_store.GetAll());
        Assert.Equal(_small, await File.ReadAllBytesAsync(installed.FilePath("config.json"), TestContext.Current.CancellationToken));
    }

    private sealed class FakeServer : HttpMessageHandler
    {
        public Dictionary<string, byte[]> Files { get; } = [];
        public List<(string Url, long? From)> Requests { get; } = [];
        public bool SupportsRanges { get; set; } = true;
        public int? BreakOnceAfter { get; set; }
        public Action? OnBreak { get; set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var url = request.RequestUri!.ToString();
            var from = request.Headers.Range?.Ranges.Single().From;
            Requests.Add((url, from));
            var file = Files.FirstOrDefault(f => url.EndsWith(f.Key, StringComparison.Ordinal)).Value;
            if (file is null)
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
            }

            var partial = from is not null && SupportsRanges;
            var body = partial ? file[(int)from!.Value..] : file;
            Stream stream = new MemoryStream(body);
            if (BreakOnceAfter is { } limit && body.Length > limit)
            {
                stream = new BreakingStream(body[..limit], OnBreak);
                BreakOnceAfter = null;
            }

            var response = new HttpResponseMessage(partial ? HttpStatusCode.PartialContent : HttpStatusCode.OK) { Content = new StreamContent(stream) };
            if (partial)
            {
                response.Content.Headers.ContentRange = new ContentRangeHeaderValue(from!.Value, file.Length - 1, file.Length);
            }

            return Task.FromResult(response);
        }
    }

    private sealed class BreakingStream(byte[] data, Action? onBreak) : MemoryStream(data)
    {
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            var read = await base.ReadAsync(buffer, cancellationToken);
            if (read > 0)
            {
                return read;
            }

            onBreak?.Invoke();
            cancellationToken.ThrowIfCancellationRequested();
            throw new IOException("Connection lost");
        }
    }
}
