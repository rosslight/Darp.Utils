namespace Darp.Utils.Dialog.Avalonia.DialogData;

using global::Avalonia.Data.Converters;

internal static class Converters
{
    /// <summary> Hides the text of a password input </summary>
    public static readonly IValueConverter PasswordChar = new FuncValueConverter<bool, char>(isPassword =>
        isPassword ? '*' : char.MinValue
    );
}
