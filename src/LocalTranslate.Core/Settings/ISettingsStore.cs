namespace LocalTranslate.Core.Settings;

public interface ISettingsStore
{
    event EventHandler? Changed;
    AppSettings Current { get; }
    void Save(AppSettings settings);
}
