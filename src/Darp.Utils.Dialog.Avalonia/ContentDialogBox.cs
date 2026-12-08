namespace Darp.Utils.Dialog.Avalonia;

using global::Avalonia.Controls;

/// <summary>
/// The box of the <see cref="ContentDialog"/>, styled as a <see cref="Border"/>.
/// Its sizes are the ones of the WinUI ContentDialog. They are default values, so any style overrides them
/// </summary>
internal sealed class ContentDialogBox : Border
{
    static ContentDialogBox()
    {
        MinWidthProperty.OverrideDefaultValue<ContentDialogBox>(320);
        MaxWidthProperty.OverrideDefaultValue<ContentDialogBox>(548);
        MinHeightProperty.OverrideDefaultValue<ContentDialogBox>(184);
        MaxHeightProperty.OverrideDefaultValue<ContentDialogBox>(756);
    }

    protected override Type StyleKeyOverride => typeof(Border);
}
