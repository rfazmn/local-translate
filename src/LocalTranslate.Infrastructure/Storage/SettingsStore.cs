using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using LocalTranslate.Core.Languages;
using LocalTranslate.Core.Localization;
using LocalTranslate.Core.Settings;
using Microsoft.Extensions.Logging;

namespace LocalTranslate.Infrastructure.Storage;

public sealed class SettingsStore : ISettingsStore
{
    private readonly string _path;
    private readonly ILogger<SettingsStore> _logger;

    public SettingsStore(AppPaths paths, ILogger<SettingsStore> logger)
    {
        _path = paths.SettingsFile;
        _logger = logger;
        Current = Load();
    }

    public event EventHandler? Changed;

    public AppSettings Current { get; private set; }

    public void Save(AppSettings settings)
    {
        if (settings == Current && File.Exists(_path))
        {
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);

        var temporary = _path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(settings, InfrastructureJsonContext.Default.AppSettings));
        File.Move(temporary, _path, overwrite: true);
        Current = settings;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private AppSettings Load()
    {
        var defaults = AppSettings.CreateDefault(CultureInfo.CurrentUICulture);
        if (!File.Exists(_path))
        {
            return defaults;
        }

        try
        {
            var loaded = Read(defaults);
            var home = Language.IsKnown(loaded.HomeLanguage) ? loaded.HomeLanguage : defaults.HomeLanguage;
            return loaded with
            {
                HomeLanguage = home,
                OtherLanguage = new[] { loaded.OtherLanguage, defaults.OtherLanguage, defaults.HomeLanguage }.First(l => Language.IsKnown(l) && l != home),
                AppLanguage = Texts.Languages.ContainsKey(loaded.AppLanguage) ? loaded.AppLanguage : "",
                Hotkey = UsableOr(loaded.Hotkey, defaults.Hotkey),
                ReplaceHotkey = UsableOr(loaded.ReplaceHotkey, defaults.ReplaceHotkey),
                AreaHotkey = UsableOr(loaded.AreaHotkey, defaults.AreaHotkey),
                ReadAloudHotkey = UsableOr(loaded.ReadAloudHotkey, defaults.ReadAloudHotkey),
                OpenHotkey = UsableOr(loaded.OpenHotkey, defaults.OpenHotkey),
                UnloadAfterMinutes = Math.Clamp(loaded.UnloadAfterMinutes, 0, 24 * 60),
            };
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(e, "Settings could not be read. Using defaults; the file is kept until the next save.");
            return defaults;
        }
    }

    private static string UsableOr(string hotkey, string standard) =>
        hotkey.Length == 0 || HotkeyGesture.TryParse(hotkey, out _) ? hotkey : standard;

    private AppSettings Read(AppSettings defaults)
    {
        var typeInfo = InfrastructureJsonContext.Default.AppSettings;
        var merged = JsonSerializer.SerializeToNode(defaults, typeInfo)!.AsObject();
        foreach (var (name, value) in JsonNode.Parse(ConfigFile.Read(_path))?.AsObject() ?? [])
        {
            if (value is not null)
            {
                merged[name] = value.DeepClone();
            }
        }

        return merged.Deserialize(typeInfo) ?? defaults;
    }
}
