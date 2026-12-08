namespace Darp.Utils.Dialog.Avalonia.DialogData;

using Darp.Utils.Dialog.DialogData;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;

/// <summary> Creates the views of the dialog data of Darp.Utils.Dialog </summary>
internal sealed class DialogDataViewLocator : IDataTemplate
{
    public Control? Build(object? param) =>
        param switch
        {
            InputDialogViewModel vm => new InputDialogView { DataContext = vm },
            MessageBoxViewModel vm => new MessageBoxView { DataContext = vm },
            UsernamePasswordViewModel vm => new UsernamePasswordView { DataContext = vm },
            _ => null,
        };

    public bool Match(object? data) => data is InputDialogViewModel or MessageBoxViewModel or UsernamePasswordViewModel;
}
