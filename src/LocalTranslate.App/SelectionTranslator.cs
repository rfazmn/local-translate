using LocalTranslate.App.ViewModels;
using LocalTranslate.App.Views;
using LocalTranslate.Core.History;
using LocalTranslate.Core.Languages;
using LocalTranslate.Core.Localization;
using LocalTranslate.Core.Screen;
using LocalTranslate.Core.Selection;
using Microsoft.Extensions.Logging;

namespace LocalTranslate.App;

public sealed class SelectionTranslator : IDisposable
{
    private readonly AppServices _services;
    private readonly ILogger _logger;
    private readonly PopupViewModel _popup;
    private readonly ReadAloudViewModel _readAloud;
    private readonly ReplacementHistory _replaced = new();
    private PopupWindow? _window;
    private CancellationTokenSource? _current;
    private SelectionResult? _selection;

    public SelectionTranslator(AppServices services, Action showMainWindow, MainViewModel main)
    {
        _services = services;
        _logger = services.Loggers.CreateLogger<SelectionTranslator>();
        _popup = new PopupViewModel(services.Translator, new ReadAloudViewModel(services.Voices, _logger), new HistoryRecorder(services.History, services.Settings));
        _readAloud = new ReadAloudViewModel(services.Voices, _logger);
        main.Settings.LanguagesChanged += (_, _) => _replaced.Clear();
        _popup.CloseRequested += (_, _) => Close();
        _popup.ReplaceRequested += (_, _) => _ = RunAsync(ReplaceSelectionAsync);
        _popup.SwapRequested += (_, _) => _ = SwapAsync();
        _popup.OpenInAppRequested += (_, _) =>
        {
            if (_popup is { NeedsModel: true, Pair: { } pair })
            {
                main.ShowModelsFor(pair);
            }
            else
            {
                main.Translation.Load(_popup.SourceText, _popup.TranslatedText, _popup.Pair);
                main.SelectedTab = MainViewModel.TranslateTab;
            }

            Close();
            showMainWindow();
        };
    }

    public Task TranslateAsync()
    {
        Close();
        return RunAsync(token => TranslateSelectionAsync(false, token));
    }

    public Task ReplaceAsync()
    {
        Close();
        return RunAsync(async token =>
        {
            await TranslateSelectionAsync(true, token);
            if (_popup.HasTranslation)
            {
                await ReplaceSelectionAsync(token);
            }
        });
    }

    public Task ReadAloudAsync()
    {
        if (_readAloud.IsSpeaking)
        {
            _readAloud.Stop();
            return Task.CompletedTask;
        }

        Close();
        return RunAsync(async token =>
        {
            var selection = await _services.Selection.ReadAsync(token);
            token.ThrowIfCancellationRequested();
            if (selection.Status != SelectionStatus.Success)
            {
                _popup.ShowProblem(Explain(selection.Status));
                Show(selection.Anchor);
                return;
            }

            var language = (await _services.Translator.ResolvePairAsync(selection.Text, token)).Source;
            _readAloud.Offer(selection.Text, language);
            if (_readAloud.IsAvailable)
            {
                _ = _readAloud.ToggleAsync();
                return;
            }

            _popup.ShowProblem(_services.Catalog.Voices.Any(v => v.TargetLanguage == language)
                ? Texts.Get("The voice for {0} is not installed. Download it on the Models page.", Language.Get(language))
                : Texts.Get("There is no voice for {0} yet.", Language.Get(language)));
            Show(selection.Anchor);
        });
    }

    public Task TranslateImageAsync(ScreenImage image)
    {
        Close();
        return RunAsync(async token =>
        {
            _popup.BeginReading();
            Show(image.Area);
            var found = await Task.Run(() => _services.ScreenText.ReadAsync(image, token), token);
            _logger.LogInformation("Screen area {Width}x{Height}: {Status}, {Length} characters", image.Width, image.Height, found.Status, found.Text.Length);
            if (found.Status != ScreenTextStatus.Success)
            {
                _popup.ShowProblem(found.Status == ScreenTextStatus.NoText
                    ? Texts.Get("No text found in this area.") + ExplainMissing(found.Missing)
                    : Texts.Get("Windows cannot read text from the screen on this computer.") + ExplainMissing(found.Missing));
                return;
            }

            _popup.Begin(found.Text, isReplaceable: false, keepLines: true);
            await _popup.TranslateAsync(null, token);
            if (found.Missing is not null)
            {
                _popup.ShowNotice(ExplainMissing(found.Missing).TrimStart());
            }

            await _popup.ShowMeaningsAsync(token);
        });
    }

    private Task SwapAsync()
    {
        if (_popup.Pair is not { } pair || _popup.SourceText.Length == 0)
        {
            return Task.CompletedTask;
        }

        Cancel();
        return RunAsync(async token =>
        {
            await _popup.TranslateAsync(new LanguagePair(pair.Target, pair.Source), token);
            await _popup.ShowMeaningsAsync(token);
        });
    }

    private static string ExplainMissing(Language? language) => language is null
        ? ""
        : " " + Texts.Get("To read {0} well, add {0} in the Windows settings under Time & Language > Language.", language);

    private async Task TranslateSelectionAsync(bool isOwnText, CancellationToken cancellationToken)
    {
        var selection = await _services.Selection.ReadAsync(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        if (selection.Status != SelectionStatus.Success)
        {
            _popup.ShowProblem(Explain(selection.Status));
            Show(selection.Anchor);
            return;
        }

        _selection = selection;
        _popup.Begin(selection.Text, selection.CanReplace && !isOwnText, keepLines: isOwnText);
        Show(selection.Anchor);
        if (_replaced.Find(selection.Text) is var (original, pair))
        {
            _popup.ShowOriginal(original.Trim(), new LanguagePair(pair.Target, pair.Source));
        }
        else
        {
            await _popup.TranslateAsync(isOwnText ? _services.Translator.ResolvePair(selection.Text, isOwnText: true) : null, cancellationToken);
            if (!isOwnText)
            {
                await _popup.ShowMeaningsAsync(cancellationToken);
            }
        }
    }

    private async Task ReplaceSelectionAsync(CancellationToken cancellationToken)
    {
        if (_selection is not { } selection || _popup.Pair is not { } pair)
        {
            return;
        }

        var text = ReplacementText.Compose(selection.Text, _popup.TranslatedText);
        var status = await _services.Replacer.ReplaceAsync(selection, text, cancellationToken);
        if (status == ReplaceStatus.Success)
        {
            _replaced.Add(selection.Text, text, pair);
        }

        cancellationToken.ThrowIfCancellationRequested();
        if (status == ReplaceStatus.Success)
        {
            Close();
        }
        else
        {
            _popup.ShowNotice(Explain(status));
        }
    }

    private async Task RunAsync(Func<CancellationToken, Task> action)
    {
        _current ??= new CancellationTokenSource();
        var token = _current.Token;
        try
        {
            await action(token);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Translating the selection failed");
            if (!token.IsCancellationRequested)
            {
                _popup.ShowProblem(Texts.Get("Something went wrong. The log file has details."));
            }
        }
    }

    private void Show(ScreenRect anchor)
    {
        _window ??= new PopupWindow(_services.PopupDismissal, Close) { DataContext = _popup };
        _window.ShowAt(anchor);
    }

    public void Close()
    {
        Cancel();
        _selection = null;
        _popup.ReadAloud.Stop();
        _readAloud.Stop();
        _window?.HidePopup();
    }

    private void Cancel()
    {
        _current?.Cancel();
        _current?.Dispose();
        _current = null;
    }

    private static string Explain(SelectionStatus status) => status switch
    {
        SelectionStatus.NothingSelected => Texts.Get("No selected text found. Select some text, then try again."),
        SelectionStatus.ElevatedTarget => Texts.Get("This app runs as administrator, so Windows does not let Local Translate read its text."),
        SelectionStatus.PasswordField => Texts.Get("This is a password field, so its text is not read."),
        SelectionStatus.TerminalUnsupported => Texts.Get("This could be a terminal, where Ctrl+C would stop a running program. Copy the text yourself and paste it into Local Translate."),
        SelectionStatus.ClipboardUnavailable => Texts.Get("This app only shares text through the clipboard, which is busy or holds data that could not be restored."),
        SelectionStatus.KeysHeld => Texts.Get("The hotkey was held down too long. Press it briefly."),
        _ => Texts.Get("The selected text could not be read."),
    };

    private static string Explain(ReplaceStatus status) => status switch
    {
        ReplaceStatus.SelectionChanged => Texts.Get("Your text was not replaced, because the selection has changed."),
        ReplaceStatus.ClipboardUnavailable => Texts.Get("Your text was not replaced, because the clipboard is busy or holds data that could not be restored."),
        ReplaceStatus.KeysHeld => Texts.Get("Your text was not replaced, because the hotkey was held down too long. Press it briefly."),
        _ => Texts.Get("This text cannot be replaced here. You can copy the translation instead."),
    };

    public void Dispose()
    {
        Close();
        _readAloud.Dispose();
        _window?.Close();
    }
}
