using System.Security.Cryptography;
using LocalTranslate.Core.Models;

namespace LocalTranslate.Tests;

internal static class Fake
{
    public static CatalogModel Model(string source, string target, params (string Path, byte[] Content)[] files) => new()
    {
        Id = $"fake-{source}-{target}",
        Name = "Fake",
        SourceLanguage = source,
        TargetLanguage = target,
        Backend = "fake",
        Author = "Tests",
        Description = "",
        Repository = "tests/fake",
        Revision = new string('a', 40),
        OriginalRepository = "tests/fake",
        License = "MIT",
        LicenseUrl = "https://example.com/license",
        Attribution = "Tests",
        Files = [.. files.Select(f => new ModelFile(f.Path, f.Content.Length, Convert.ToHexStringLower(SHA256.HashData(f.Content))))],
    };
}
