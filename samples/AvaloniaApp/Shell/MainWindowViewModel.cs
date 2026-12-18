namespace AvaloniaApp.Shell;

using AvaloniaApp.Features.Dialogs;
using AvaloniaApp.Features.Scrolling;
using AvaloniaApp.Features.Settings;
using AvaloniaApp.Features.Validation;
using AvaloniaApp.Localization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Darp.Utils.Dialog;

public sealed partial class MainWindowViewModel(IDialogService dialogService) : ViewModelBase
{
    public Resources I18N { get; } = Resources.Default;

    public SettingsViewModel Settings { get; } = new();

    public ScrollingViewModel Scrolling { get; } = new();

    public SignUpViewModel Validation { get; } = new();

    public DialogsViewModel Dialogs { get; } = new(dialogService.WithDialogRoot<MainWindowViewModel>());

    /// <summary> Whether the pane shows the names of the pages, or only their icons </summary>
    [ObservableProperty]
    public partial bool IsPaneOpen { get; set; } = true;

    [RelayCommand]
    private void TogglePane() => IsPaneOpen = !IsPaneOpen;
}
