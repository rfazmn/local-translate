using LocalTranslate.Core.Selection;

namespace LocalTranslate.Core.Platform;

public interface IPopupDismissal
{
    IDisposable Watch(Func<ScreenRect> getBounds, Action onDismiss);
}
