using Microsoft.Extensions.Logging;

namespace LocalTranslate.Infrastructure.Storage;

internal static class Folders
{
    public static void TryDelete(string folder, ILogger logger)
    {
        try
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(e, "A folder that is no longer needed could not be deleted. It will be deleted later.");
        }
    }
}
