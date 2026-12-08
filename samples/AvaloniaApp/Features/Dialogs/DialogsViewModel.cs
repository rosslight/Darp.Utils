namespace AvaloniaApp.Features.Dialogs;

using System.ComponentModel.DataAnnotations;
using AvaloniaApp.Localization;
using AvaloniaApp.Shell;
using CommunityToolkit.Mvvm.Input;
using Darp.Utils.Dialog;
using Darp.Utils.Dialog.DialogData;

public sealed partial class DialogsViewModel(IDialogService dialogService) : ViewModelBase
{
    public Resources I18N { get; } = Resources.Default;

    [RelayCommand]
    private async Task ShowMessageBoxAsync(CancellationToken cancellationToken) =>
        await dialogService
            .CreateMessageBoxDialog(I18N.Dialogs_MessageBox_Header, I18N.Dialogs_MessageBox_Message)
            .SetPrimaryButton(I18N.Common_Ok)
            .ShowAsync(cancellationToken);

    [RelayCommand]
    private async Task ShowInputAsync(CancellationToken cancellationToken)
    {
        ContentDialogResult<InputDialogViewModel> result = await dialogService
            .CreateInputDialog(I18N.Dialogs_Input_Header, I18N.Dialogs_Input_Message)
            .SetCloseButton(I18N.Common_Cancel)
            .SetPrimaryButton(I18N.Common_Ok)
            .ConfigureInput(validateInput: input =>
                input?.Length > 10 ? new ValidationResult(I18N.Dialogs_Input_TooLong) : null
            )
            .ShowAsync(cancellationToken);
        if (!result.IsPrimary || !result.TryGetResultData(out string? name))
            return;
        await dialogService
            .CreateMessageBoxDialog(I18N.Dialogs_Input_Header, I18N.FormatDialogs_Input_Result(name))
            .SetPrimaryButton(I18N.Common_Ok)
            .ShowAsync(cancellationToken);
    }

    /// <remarks> The texts of this dialog are not localized </remarks>
    [RelayCommand]
    private async Task ShowSignInAsync(CancellationToken cancellationToken) =>
        await dialogService
            .CreateUsernamePasswordDialog(I18N.Dialogs_SignIn_Header)
            .ConfigurePasswordStep(
                "Enter password",
                checkHandler: async (username, password, token) =>
                {
                    // A slow sign in that accepts any password equal to the user name
                    await Task.Delay(1000, token);
                    return username == password;
                }
            )
            .ShowAsync(cancellationToken);

    [RelayCommand]
    private async Task ShowWideAsync(CancellationToken cancellationToken) =>
        await dialogService
            .CreateMessageBoxDialog(I18N.Dialogs_Wide_Header, I18N.Dialogs_Wide_Message)
            .SetPrimaryButton(I18N.Common_Ok)
            .AddClass("wide")
            .ShowAsync(cancellationToken);

    [RelayCommand]
    private async Task ShowAutoCloseAsync(CancellationToken cancellationToken)
    {
        // Disposing the dialog closes it
        using DialogAwaitable<MessageBoxViewModel> dialog = dialogService
            .CreateMessageBoxDialog(I18N.Dialogs_AutoClose_Header, I18N.Dialogs_AutoClose_Message)
            .SetPrimaryButton(I18N.Common_Ok)
            .ShowAsync(cancellationToken);
        await Task.Delay(2000, dialog.Token).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
    }
}
