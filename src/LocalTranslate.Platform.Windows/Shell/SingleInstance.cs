namespace LocalTranslate.Platform.Windows.Shell;

public sealed class SingleInstance : IDisposable
{
    private readonly EventWaitHandle _signal;
    private RegisteredWaitHandle? _registration;

    public SingleInstance(string name)
    {
        _signal = new EventWaitHandle(false, EventResetMode.AutoReset, $@"Local\{name}", out var isFirst);
        IsFirst = isFirst;
    }

    public bool IsFirst { get; }

    public void SignalFirst() => _signal.Set();

    public void OnSignal(Action action) =>
        _registration = ThreadPool.RegisterWaitForSingleObject(_signal, (_, _) => action(), null, Timeout.Infinite, executeOnlyOnce: false);

    public void Dispose()
    {
        _registration?.Unregister(null);
        _signal.Dispose();
    }
}
