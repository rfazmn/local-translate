using LocalTranslate.Core.Screen;

namespace LocalTranslate.Core.Platform;

public interface IScreenCapture
{
    ScreenImage CaptureAll();
}
