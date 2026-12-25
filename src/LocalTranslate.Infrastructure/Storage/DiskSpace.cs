using LocalTranslate.Core.Localization;

namespace LocalTranslate.Infrastructure.Storage;

internal static class DiskSpace
{
    private const long Reserve = 100L << 20;

    public static void Ensure(AppPaths paths, long needed)
    {
        var free = new DriveInfo(Path.GetPathRoot(paths.Root)!).AvailableFreeSpace;
        if (free < needed + Reserve)
        {
            throw new IOException(Texts.Get("Not enough disk space: {0:N0} MB needed, {1:N0} MB free.", needed >> 20, free >> 20));
        }
    }
}
