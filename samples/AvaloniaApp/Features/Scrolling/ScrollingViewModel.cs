namespace AvaloniaApp.Features.Scrolling;

using System.Collections.ObjectModel;
using AvaloniaApp.Localization;
using AvaloniaApp.Shell;
using CommunityToolkit.Mvvm.Input;

public sealed partial class ScrollingViewModel : ViewModelBase
{
    private int _sequence;

    public ScrollingViewModel()
    {
        DateTime now = DateTime.Now;
        for (int i = 30; i > 0; i--)
            Entries.Add(new LogEntry(++_sequence, now.AddSeconds(-i)));
    }

    public Resources I18N { get; } = Resources.Default;

    public ObservableCollection<LogEntry> Entries { get; } = [];

    [RelayCommand]
    public void AddEntry() => Entries.Add(new LogEntry(++_sequence, DateTime.Now));

    [RelayCommand]
    private void AddBatch()
    {
        for (int i = 0; i < 50; i++)
            AddEntry();
    }

    [RelayCommand]
    private void Clear() => Entries.Clear();
}

public sealed record LogEntry(int Number, DateTime Time);
