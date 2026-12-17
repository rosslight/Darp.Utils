namespace AvaloniaApp.Shell;

using AvaloniaApp.Features.Dialogs;
using AvaloniaApp.Features.Scrolling;
using AvaloniaApp.Features.Settings;
using AvaloniaApp.Features.Validation;
using AvaloniaApp.Localization;
using Darp.Utils.Dialog;

public sealed class MainWindowViewModel(IDialogService dialogService) : ViewModelBase
{
    public Resources I18N { get; } = Resources.Default;

    public SettingsViewModel Settings { get; } = new();

    public ScrollingViewModel Scrolling { get; } = new();

    public SignUpViewModel Validation { get; } = new();

    public DialogsViewModel Dialogs { get; } = new(dialogService.WithDialogRoot<MainWindowViewModel>());
}
