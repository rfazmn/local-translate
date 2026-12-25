using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LocalTranslate.Core.Localization;
using LocalTranslate.Core.Models;
using Microsoft.Extensions.Logging;

namespace LocalTranslate.App.ViewModels;

public sealed partial class ModelDownloadViewModel(AppServices services, ModelImportViewModel import) : ObservableObject, IDisposable
{
    private const double Megabyte = 1_000_000;

    private readonly ILogger _logger = services.Loggers.CreateLogger<ModelDownloadViewModel>();
    private HubModel? _found;

    [ObservableProperty]
    public partial bool IsOpen { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanEdit))]
    [NotifyCanExecuteChangedFor(nameof(FindCommand), nameof(DownloadCommand))]
    public partial bool IsWorking { get; private set; }

    [ObservableProperty]
    public partial bool IsDownloading { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FindCommand))]
    public partial string Name { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasFound))]
    [NotifyCanExecuteChangedFor(nameof(DownloadCommand))]
    public partial string FoundText { get; private set; } = "";

    [ObservableProperty]
    public partial double Progress { get; private set; }

    [ObservableProperty]
    public partial string Status { get; private set; } = "";

    public bool CanEdit => !IsWorking;
    public bool HasFound => FoundText.Length > 0;

    private bool CanFind => !IsWorking && !string.IsNullOrWhiteSpace(Name);
    private bool CanDownload => !IsWorking && HasFound;

    [RelayCommand]
    private void Open() => IsOpen = true;

    [RelayCommand(CanExecute = nameof(CanFind), IncludeCancelCommand = true)]
    private Task FindAsync(CancellationToken cancellationToken) => RunAsync(Texts.Get("Asking huggingface.co…"), async () =>
    {
        _found = await services.Hub.FindAsync(Name, cancellationToken);
        var license = _found.License is { } known ? Texts.Get("License: {0}.", known) : Texts.Get("It does not say which license it has.");
        FoundText = $"{_found.Repository}, {_found.TotalSize / Megabyte:0} MB. {license}";
    });

    [RelayCommand(CanExecute = nameof(CanDownload), IncludeCancelCommand = true)]
    private Task DownloadAsync(CancellationToken cancellationToken) => RunAsync(Texts.Get("Downloading…"), async () =>
    {
        var model = _found!;
        IsDownloading = true;
        var progress = new Progress<InstallProgress>(p => Progress = p.Fraction);
        var folder = await Task.Run(() => services.Hub.DownloadAsync(model, progress, cancellationToken), cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        Close();
        await import.OpenAsync(folder, model);
    });

    [RelayCommand]
    private async Task CancelAsync()
    {
        FindCommand.Cancel();
        DownloadCommand.Cancel();
        await (FindCommand.ExecutionTask ?? Task.CompletedTask);
        await (DownloadCommand.ExecutionTask ?? Task.CompletedTask);
        Close();
    }

    public void Dispose()
    {
        FindCommand.Cancel();
        DownloadCommand.Cancel();
    }

    partial void OnNameChanged(string value)
    {
        _found = null;
        FoundText = Status = "";
    }

    private async Task RunAsync(string text, Func<Task> work)
    {
        IsWorking = true;
        Progress = 0;
        Status = text;
        var result = "";
        try
        {
            await work();
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception e) when (e is ModelImportException or ModelIntegrityException or HttpRequestException or IOException or TimeoutException or UnauthorizedAccessException)
        {
            _logger.LogWarning(e, "Adding a model from huggingface.co failed");
            result = e is HttpRequestException ? Texts.Get("The download server could not be reached. Check your connection and try again.") : e.Message;
        }
        finally
        {
            IsWorking = IsDownloading = false;
            Status = result;
        }
    }

    private void Close()
    {
        Name = "";
        IsOpen = false;
    }
}
