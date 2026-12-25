using System.Diagnostics;
using LocalTranslate.Core.Models;

namespace LocalTranslate.Infrastructure.Models;

internal sealed class ProgressMeter(IProgress<InstallProgress>? progress, long total, long done)
{
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private long _done = done;
    private long _windowBytes;
    private double _windowStart;
    private double _speed;

    public void Add(long bytes)
    {
        _done += bytes;
        if (bytes > 0)
        {
            _windowBytes += bytes;
        }

        var now = _clock.Elapsed.TotalSeconds;
        var elapsed = now - _windowStart;
        if (elapsed < 0.1 && _done < total)
        {
            return;
        }

        var current = elapsed > 0 ? _windowBytes / elapsed : 0;
        _speed = _speed == 0 ? current : _speed * 0.8 + current * 0.2;
        (_windowBytes, _windowStart) = (0, now);
        progress?.Report(new InstallProgress(InstallStage.Downloading, _done, total, _speed));
    }
}
