namespace Darp.Utils.Dialog.Avalonia;

using global::Avalonia.Controls;

/// <summary>
/// The box of a content dialog, which holds its title, content and buttons. Style it to size the dialogs, e.g.
/// <c>darp|ContentDialogBox</c> for all dialogs or <c>darp|ContentDialogBox.wide</c> for the dialogs with the class
/// added by <see cref="IContentDialogBuilder{TContent}.AddClass"/>.
/// The size limits default to the ones of the WinUI ContentDialog
/// </summary>
public sealed class ContentDialogBox : Border
{
    static ContentDialogBox()
    {
        MinWidthProperty.OverrideDefaultValue<ContentDialogBox>(320);
        MaxWidthProperty.OverrideDefaultValue<ContentDialogBox>(548);
        MinHeightProperty.OverrideDefaultValue<ContentDialogBox>(184);
        MaxHeightProperty.OverrideDefaultValue<ContentDialogBox>(756);
    }
}
