using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LocalTranslate.Core.History;
using LocalTranslate.Core.Localization;

namespace LocalTranslate.App.ViewModels;

public sealed partial class HistoryViewModel(AppServices services, Action<HistoryEntry> open) : ObservableObject
{
    private const int PageSize = 50;

    private bool _isActive;
    private int _limit = PageSize;

    [ObservableProperty]
    public partial bool IsKept { get; set; } = services.Settings.Current.KeepHistory;

    [ObservableProperty]
    public partial string Query { get; set; } = "";

    [ObservableProperty]
    public partial IReadOnlyList<HistoryItem> Items { get; private set; } = [];

    [ObservableProperty]
    public partial string Summary { get; private set; } = "";

    [ObservableProperty]
    public partial bool HasEntries { get; private set; }

    [ObservableProperty]
    public partial bool HasMore { get; private set; }

    [ObservableProperty]
    public partial bool IsConfirming { get; private set; }

    public void Activate()
    {
        if (!_isActive)
        {
            _isActive = true;
            services.History.Changed += OnHistoryChanged;
        }

        _limit = PageSize;
        Refresh();
    }

    public void Deactivate()
    {
        _isActive = false;
        services.History.Changed -= OnHistoryChanged;
        Items = [];
        IsConfirming = false;
    }

    public void ShowCopyProblem() => Summary = Texts.Get("The clipboard is busy. Try again.");

    [RelayCommand]
    private void ShowMore()
    {
        _limit += PageSize;
        Refresh();
    }

    [RelayCommand]
    private void AskToClear() => IsConfirming = true;

    [RelayCommand]
    private void KeepAll() => IsConfirming = false;

    [RelayCommand]
    private void Clear()
    {
        IsConfirming = false;
        Query = "";
        services.History.Clear();
    }

    partial void OnIsKeptChanged(bool value)
    {
        services.Settings.Save(services.Settings.Current with { KeepHistory = value });
        Refresh();
    }

    partial void OnQueryChanged(string value)
    {
        _limit = PageSize;
        Refresh();
    }

    private void OnHistoryChanged(object? sender, EventArgs e) => Refresh();

    private void Refresh()
    {
        var all = services.History.Entries;
        var found = HistorySearch.Find(all, Query).ToArray();
        Items = [.. found.Take(_limit).Select(e => new HistoryItem(e, open, services.History.Remove))];
        HasEntries = all.Count > 0;
        HasMore = found.Length > _limit;
        Summary = (all.Count, found.Length) switch
        {
            (0, _) => IsKept ? Texts.Get("Nothing here yet. Your next translations will be listed.") : "",
            (_, 0) => Texts.Get("Nothing found."),
            (1, _) => Texts.Get("1 translation"),
            var (total, count) when total == count => Texts.Get("{0} translations", total),
            var (total, count) => Texts.Get("{0} of {1} translations", count, total),
        };
    }
}
