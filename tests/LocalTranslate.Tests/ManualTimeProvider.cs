namespace LocalTranslate.Tests;

internal sealed class ManualTimeProvider : TimeProvider
{
    private Action? _callback;

    public TimeSpan? DueTime { get; private set; }

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        _callback = () => callback(state);
        DueTime = dueTime;
        return new ManualTimer(this);
    }

    public void Fire() => _callback?.Invoke();

    private sealed class ManualTimer(ManualTimeProvider owner) : ITimer
    {
        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            owner.DueTime = dueTime;
            return true;
        }

        public void Dispose()
        {
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
