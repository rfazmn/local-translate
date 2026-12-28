using LocalTranslate.Core.Voices;

namespace LocalTranslate.Core.Platform;

public interface ISoundPlayer
{
    Task PlayAsync(Sound sound, CancellationToken cancellationToken);
}
