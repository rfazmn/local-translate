using System.Security.Cryptography;
using System.Text;

namespace LocalTranslate.Infrastructure.Storage;

public sealed class AppPaths
{
    public const string HomeVariable = "LOCALTRANSLATE_HOME";

    public AppPaths(string? root = null)
    {
        var custom = root ?? Environment.GetEnvironmentVariable(HomeVariable);
        Root = string.IsNullOrWhiteSpace(custom)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LocalTranslate")
            : Path.GetFullPath(custom);
        InstanceName = string.IsNullOrWhiteSpace(custom)
            ? "LocalTranslate.Show"
            : "LocalTranslate.Show." + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Root.ToUpperInvariant())), 0, 8);
    }

    public string Root { get; }
    public string InstanceName { get; }
    public string Models => Path.Combine(Root, "Models");
    public string Voices => Path.Combine(Root, "Voices");
    public string Cache => Path.Combine(Root, "Cache");
    public string Logs => Path.Combine(Root, "Logs");
    public string WordsFile => Path.Combine(Root, "Config", "words.json");
    public string HistoryFile => Path.Combine(Root, "Config", "history.json");
    public string SettingsFile => Path.Combine(Root, "Config", "settings.json");
}
