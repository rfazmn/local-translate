using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LocalTranslate.Core.Languages;
using LocalTranslate.Core.Localization;
using LocalTranslate.Core.Platform;
using Microsoft.Extensions.Logging;

namespace LocalTranslate.App.ViewModels;

public sealed partial class ReadAloudViewModel : ObservableObject, IDisposable
{
    private readonly ISpeaker _speaker;
    private readonly ILogger _logger;
    private CancellationTokenSource? _current;
    private string _text = "";
    private string _language = "";

    public ReadAloudViewModel(ISpeaker speaker, ILogger logger)
    {
        _speaker = speaker;
        _logger = logger;
        speaker.VoicesChanged += OnVoicesChanged;
    }

    [ObservableProperty]
    public partial bool IsAvailable { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Label))]
    public partial bool IsSpeaking { get; private set; }

    [ObservableProperty]
    public partial string Hint { get; private set; } = "";

    public string Label => IsSpeaking ? Texts.Get("Stop") : Texts.Get("Listen");

    public void Offer(string text, string language)
    {
        if (text != _text || language != _language)
        {
            Stop();
            (_text, _language) = (text, language);
        }

        IsAvailable = !string.IsNullOrWhiteSpace(text) && _speaker.CanSpeak(language);
        Hint = IsAvailable ? Texts.Get("Read the {0} text aloud", Language.Get(language)) : "";
    }

    public void Clear() => Offer("", "");

    public void Stop() => _current?.Cancel();

    [RelayCommand(AllowConcurrentExecutions = true)]
    public async Task ToggleAsync()
    {
        if (IsSpeaking || !IsAvailable)
        {
            Stop();
            return;
        }

        using var current = _current = new CancellationTokenSource();
        IsSpeaking = true;
        try
        {
            var (text, language) = (_text, _language);
            await Task.Run(() => _speaker.SpeakAsync(text, language, current.Token), current.Token);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Reading aloud failed");
        }
        finally
        {
            IsSpeaking = false;
            _current = null;
        }
    }

    public void Dispose()
    {
        _speaker.VoicesChanged -= OnVoicesChanged;
        Stop();
    }

    private void OnVoicesChanged(object? sender, EventArgs e) => Dispatcher.UIThread.Post(() => Offer(_text, _language));
}
