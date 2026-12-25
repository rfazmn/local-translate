namespace LocalTranslate.Tests;

internal sealed class TemporaryFolder : IDisposable
{
    public string Path { get; } = Directory.CreateTempSubdirectory("localtranslate-test-").FullName;
    public void Dispose() => Directory.Delete(Path, recursive: true);
}
