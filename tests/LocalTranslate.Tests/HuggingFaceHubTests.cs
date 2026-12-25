using System.Security.Cryptography;
using LocalTranslate.Core.Models;
using LocalTranslate.Infrastructure.Models;
using LocalTranslate.Infrastructure.Storage;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace LocalTranslate.Tests;

public sealed class HuggingFaceHubTests : IDisposable
{
    private const string ConfigHash = "9e26dfeeb6e641a33dae4961196235bdb965b21b";

    private readonly TemporaryFolder _folder = new();
    private readonly FakeHub _server = new();
    private readonly byte[] _weights = [.. Enumerable.Range(0, 5000).Select(i => (byte)(i * 7))];

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private HuggingFaceHub Hub => new(new HttpClient(_server), new AppPaths(_folder.Path), new FakeFolderReader(), NullLogger<HuggingFaceHub>.Instance) { RetryDelay = TimeSpan.Zero };

    public HuggingFaceHubTests()
    {
        var sha256 = Convert.ToHexStringLower(SHA256.HashData(_weights));
        _server.Models["Xenova/opus-mt-en-sv"] = $$$"""
            {"id":"Xenova/opus-mt-en-sv","sha":"abc","gated":false,"cardData":{"base_model":"Helsinki-NLP/opus-mt-en-sv"},"siblings":[
              {"rfilename":"config.json","size":2,"blobId":"{{{ConfigHash}}}"},
              {"rfilename":"extra.onnx","size":9,"blobId":"x"},
              {"rfilename":"weights_int8.onnx","size":5000,"blobId":"y","lfs":{"sha256":"{{{sha256}}}","size":5000}}]}
            """;
        _server.Models["Helsinki-NLP/opus-mt-en-sv"] = """{"id":"Helsinki-NLP/opus-mt-en-sv","sha":"def","cardData":{"license":"apache-2.0"},"siblings":[{"rfilename":"pytorch_model.bin","size":1,"blobId":"z"}]}""";
        _server.Models["someone/closed"] = """{"id":"someone/closed","sha":"1","gated":"manual","siblings":[]}""";
        _server.Files["/Xenova/opus-mt-en-sv/resolve/abc/config.json"] = "{}"u8.ToArray();
        _server.Files["/Xenova/opus-mt-en-sv/resolve/abc/weights_int8.onnx"] = _weights;
    }

    public void Dispose() => _folder.Dispose();

    [Theory]
    [InlineData("Xenova/opus-mt-en-sv")]
    [InlineData(" opus-mt-en-sv ")]
    [InlineData("https://huggingface.co/Xenova/opus-mt-en-sv")]
    [InlineData("huggingface.co/Xenova/opus-mt-en-sv/tree/main?x=1")]
    [InlineData("https://hf.co/Helsinki-NLP/opus-mt-en-sv")]
    public async Task FindAsync_NameOrLink_FindsTheConvertedModel(string text)
    {
        var model = await Hub.FindAsync(text, Token);
        Assert.Equal("Xenova/opus-mt-en-sv", model.Repository);
        Assert.Equal("apache-2.0", model.License);
        Assert.Equal(["config.json", "weights_int8.onnx"], model.Files.Select(f => f.Path));
        Assert.Equal(5002, model.TotalSize);
    }

    [Theory]
    [InlineData("nobody/nothing", "no public model")]
    [InlineData("someone/closed", "needs an account")]
    [InlineData("two words", "Enter a name")]
    [InlineData("https://example.com/a/b", "Enter a name")]
    [InlineData("../../etc", "Enter a name")]
    public async Task FindAsync_NotUsable_ExplainsWhy(string text, string expected) =>
        Assert.Contains(expected, (await Assert.ThrowsAsync<ModelImportException>(() => Hub.FindAsync(text, Token))).Message, StringComparison.Ordinal);

    [Fact]
    public async Task DownloadAsync_ValidFiles_GivesAFolderAndDiscardRemovesIt()
    {
        var hub = Hub;
        var model = await hub.FindAsync("opus-mt-en-sv", Token);
        var folder = await hub.DownloadAsync(model, null, Token);
        Assert.Equal("opus-mt-en-sv", Path.GetFileName(folder));
        Assert.Equal(_weights, await File.ReadAllBytesAsync(Path.Combine(folder, "weights_int8.onnx"), Token));
        hub.Discard(model);
        Assert.False(Directory.Exists(folder));
    }

    [Theory]
    [InlineData("config.json")]
    [InlineData("weights_int8.onnx")]
    public async Task DownloadAsync_ChangedFile_IsRejected(string file)
    {
        var content = _server.Files[$"/Xenova/opus-mt-en-sv/resolve/abc/{file}"];
        _server.Files[$"/Xenova/opus-mt-en-sv/resolve/abc/{file}"] = [.. content.Select(b => (byte)(b ^ 1))];
        var hub = Hub;
        var model = await hub.FindAsync("opus-mt-en-sv", Token);
        await Assert.ThrowsAsync<ModelIntegrityException>(() => hub.DownloadAsync(model, null, Token));
    }

    [Fact]
    public void GitHashOf_KnownContent_MatchesGit() => Assert.Equal(ConfigHash, HuggingFaceHub.GitHashOf("{}"u8.ToArray()));
}
