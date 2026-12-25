using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LocalTranslate.Core.Languages;
using LocalTranslate.Core.Localization;
using LocalTranslate.Core.Models;
using LocalTranslate.Core.Translation;
using Microsoft.Extensions.Logging;

namespace LocalTranslate.App.ViewModels;

public sealed partial class ModelItemViewModel(CatalogModel model, AppServices services) : ObservableObject
{
    private readonly ILogger _logger = services.Loggers.CreateLogger<ModelItemViewModel>();

    public string Id => model.Id;
    public string Name => model.Name;
    public LanguagePair Pair => model.Pair;
    public string Languages => TranslationResult.Describe(model.Pair);
    public string ForeignLanguage => Language.Get(model.SourceLanguage == "en" ? model.TargetLanguage : model.SourceLanguage).ToString();
    public string Description => Texts.Get(model.Description);
    public string Attribution => model.Attribution;
    public string LicenseLabel => Texts.Get("License: {0}", model.License);
    public bool IsImported => model.IsImported;
    public Uri? LicenseUrl => IsImported ? null : new(model.LicenseUrl);
    public Uri? SourceUrl => IsImported ? null : model.RepositoryUrl;
    public long Size => model.TotalSize;
    public string SizeText => FormatSize(Size);
    public string ConsentText => Texts.Get("This downloads {0} from huggingface.co and uses about {1} of disk space. The model is by {2} and licensed under {3}.", SizeText, FormatSize(2 * Size), model.Author, model.License);

    public string RemovalText => IsImported
        ? Texts.Get("Remove this model? The folder you added it from is not changed.")
        : Texts.Get("Remove this model? You need internet access to download it again.");

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanStart), nameof(CanRemove))]
    public partial bool IsInstalled { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanUse))]
    public partial bool HasOtherInUse { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanStart), nameof(StartLabel))]
    public partial bool HasUpdate { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanStart), nameof(StartLabel), nameof(CanDiscard))]
    public partial bool IsPaused { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanStart))]
    public partial bool IsAskingConsent { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanRemove))]
    public partial bool IsAskingRemoval { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanStart), nameof(CanRemove), nameof(CanDiscard), nameof(CanUse))]
    public partial bool IsWorking { get; private set; }

    [ObservableProperty]
    public partial double Progress { get; private set; }

    [ObservableProperty]
    public partial string Status { get; private set; } = "";

    public bool CanStart => (!IsInstalled || HasUpdate) && !IsWorking && !IsAskingConsent;
    public bool CanRemove => IsInstalled && !IsWorking && !IsAskingRemoval;
    public bool CanDiscard => IsPaused && !IsWorking;
    public bool CanUse => HasOtherInUse && !IsWorking;
    public string StartLabel => IsPaused ? Texts.Get("Resume") : HasUpdate ? Texts.Get("Update") : Texts.Get("Download");

    public void Refresh()
    {
        var installed = services.Installed.GetAll().FirstOrDefault(m => m.Info.Id == model.Id);
        HasOtherInUse = installed is not null && services.Installed.Find(model.Pair)?.Info.Id != model.Id;
        IsInstalled = installed is not null;
        HasUpdate = installed is not null && !installed.Info.HasSameFiles(model);
        var partial = services.Installer.GetPartialSize(model);
        IsPaused = partial > 0;
        if (IsWorking)
        {
            return;
        }

        Progress = (double)partial / model.TotalSize;
        Status = IsPaused ? Texts.Get("Paused at {0} of {1}", FormatSize(partial), SizeText) : HasUpdate ? Texts.Get("Update available")
            : HasOtherInUse ? Texts.Get("Installed, but another model is used for these languages") : IsInstalled ? Texts.Get("Installed") : "";
    }

    [RelayCommand]
    private void AskConsent() => IsAskingConsent = true;

    [RelayCommand]
    private void DeclineConsent() => IsAskingConsent = false;

    [RelayCommand(IncludeCancelCommand = true)]
    private async Task AcceptAndInstallAsync(CancellationToken cancellationToken)
    {
        IsAskingConsent = false;
        IsWorking = true;
        Status = Texts.Get("Connecting…");
        var problem = "";
        try
        {
            var progress = new Progress<InstallProgress>(Report);
            await Task.Run(() => services.Installer.InstallAsync(model, LicenseConsent.For(model), progress, cancellationToken), cancellationToken);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception e) when (e is HttpRequestException or IOException or TimeoutException or ModelIntegrityException or UnauthorizedAccessException)
        {
            _logger.LogError(e, "Installing {Model} failed", model.Id);
            problem = e is HttpRequestException ? Texts.Get("The download server could not be reached. Check your connection and try again.") : e.Message;
        }
        finally
        {
            IsWorking = false;
            Refresh();
            if (problem.Length > 0)
            {
                Status = problem;
            }
        }
    }

    private void Report(InstallProgress progress)
    {
        if (!IsWorking)
        {
            return;
        }

        Progress = progress.Fraction;
        Status = progress.Stage == InstallStage.Verifying
            ? Texts.Get("Checking files…")
            : Texts.Get("{0} of {1}, {2}/s", FormatSize(progress.BytesDone), SizeText, FormatSize((long)progress.BytesPerSecond));
    }

    [RelayCommand]
    private void Discard()
    {
        try
        {
            services.Installer.DiscardPartial(model);
            Refresh();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(e, "Discarding the download of {Model} failed", model.Id);
            Refresh();
            Status = Texts.Get("Some files are in use and could not be deleted.");
        }
    }

    [RelayCommand]
    private void Use()
    {
        try
        {
            services.Installed.Use(model.Id);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(e, "Choosing {Model} failed", model.Id);
            Status = e.Message;
        }
    }

    [RelayCommand]
    private void AskRemoval() => IsAskingRemoval = true;

    [RelayCommand]
    private void KeepModel() => IsAskingRemoval = false;

    [RelayCommand]
    private async Task RemoveAsync()
    {
        IsAskingRemoval = false;
        try
        {
            await services.Translator.UnloadAsync();
            services.Installed.Remove(model.Id);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(e, "Removing {Model} failed", model.Id);
            Dispatcher.UIThread.Post(() => Status = Texts.Get("Some files are in use and could not be deleted."));
        }
    }

    public static string FormatSize(long bytes) => bytes >= 1_000_000 ? $"{bytes / 1e6:N0} MB" : $"{bytes / 1e3:N0} KB";
}
