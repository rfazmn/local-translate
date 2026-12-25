using LocalTranslate.Core.Settings;

namespace LocalTranslate.Core.Platform;

public interface IKeyLabels
{
    string Describe(HotkeyGesture gesture);
}
