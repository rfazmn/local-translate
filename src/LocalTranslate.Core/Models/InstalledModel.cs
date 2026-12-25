namespace LocalTranslate.Core.Models;

public sealed record InstalledModel(InstalledModelManifest Manifest, string Directory)
{
    public CatalogModel Info => Manifest.Model;
    public string FilePath(string relativePath) => Path.Combine(Directory, relativePath.Replace('/', Path.DirectorySeparatorChar));

    public long GetDiskSize()
    {
        try
        {
            return new DirectoryInfo(Directory).EnumerateFiles("*", SearchOption.AllDirectories).Sum(f => f.Length);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return Info.TotalSize;
        }
    }
}
