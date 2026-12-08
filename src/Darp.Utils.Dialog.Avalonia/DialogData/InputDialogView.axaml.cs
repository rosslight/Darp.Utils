namespace Darp.Utils.Dialog.Avalonia.DialogData;

using global::Avalonia.Controls;
using global::Avalonia.Interactivity;

/// <summary> The view of a <see cref="Darp.Utils.Dialog.DialogData.InputDialogViewModel"/> </summary>
internal sealed partial class InputDialogView : UserControl
{
    public InputDialogView() => InitializeComponent();

    // The input is focused even when a selectable message comes first
    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        InputBox.Focus();
    }
}
