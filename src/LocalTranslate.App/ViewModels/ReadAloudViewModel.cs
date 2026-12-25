using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LocalTranslate.Core.Languages;
using LocalTranslate.Core.Localization;
using LocalTranslate.Core.Platform;
using Microsoft.Extensions.Logging;

namespace LocalTranslate.App.ViewModels;

public sealed partial class ReadAloudViewModel(ISpeaker speaker, ILogger logger) : ObservableObject, IDisposable
{
    private CancellationTokenSource? _current;
    private string _text = "";
    private string? _language;

    [ObservableProperty]
    public partial bool IsAvailable { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Label))]
    public partial bool IsSpeaking { get; private set; }

    [ObservableProperty]
    public partial string Hint { get; private set; } = "";

    public string Label => IsSpeaking ? Texts.Get("Stop") : Texts.Get("Listen");

    public void Offer(params (string Text, string Language)[] texts)
    {
        var (text, language) = texts.FirstOrDefault(t => !string.IsNullOrWhiteSpace(t.Text) && speaker.CanSpeak(t.Language));
        if (text == _text && language == _language)
        {
            return;
        }

        Stop();
        (_text, _language) = (text ?? "", language);
        IsAvailable = language is not null;
        Hint = language is null ? "" : Texts.Get("Read the {0} text aloud", Language.Get(language));
    }

    public void Stop() => _current?.Cancel();

    [RelayCommand(AllowConcurrentExecutions = true)]
    public async Task ToggleAsync()
    {
        if (IsSpeaking || _language is not { } language)
        {
            Stop();
            return;
        }

        using var current = _current = new CancellationTokenSource();
        IsSpeaking = true;
        try
        {
            var text = _text;
            await Task.Run(() => speaker.SpeakAsync(text, language, current.Token), current.Token);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception e)
        {
            logger.LogError(e, "Reading aloud failed");
        }
        finally
        {
            IsSpeaking = false;
            _current = null;
        }
    }

    public void Dispose() => Stop();
}
