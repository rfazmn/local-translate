using LocalTranslate.Core.Settings;

namespace LocalTranslate.Tests;

internal sealed class MemorySettings(AppSettings settings) : ISettingsStore
{
    public event EventHandler? Changed;
    public AppSettings Current { get; private set; } = settings;

    public void Save(AppSettings settings)
    {
        Current = settings;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
