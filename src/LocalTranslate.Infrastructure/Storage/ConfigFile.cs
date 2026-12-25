using Microsoft.Extensions.Logging;

namespace LocalTranslate.Infrastructure.Storage;

internal static class ConfigFile
{
    public const string DamagedSuffix = ".damaged";
    private const int MaxAttempts = 6;
    private static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(100);

    public static string Read(string path)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return File.ReadAllText(path);
            }
            catch (IOException) when (attempt < MaxAttempts)
            {
                Thread.Sleep(RetryDelay);
            }
        }
    }

    public static bool TryKeepDamagedCopy(string path, ILogger logger)
    {
        try
        {
            File.Copy(path, path + DamagedSuffix, overwrite: true);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning("No copy of the unreadable file could be kept ({Error})", e.GetType().Name);
            return false;
        }
    }
}
