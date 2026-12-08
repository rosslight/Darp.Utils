namespace AvaloniaApp.Localization;

/// <summary> Validation attributes read their messages from static properties, see <c>ErrorMessageResourceType</c> </summary>
public static class ValidationMessages
{
    public static string Required => Resources.Default.Validation_Required;
    public static string InvalidEmail => Resources.Default.Validation_InvalidEmail;
    public static string TooShort => Resources.Default.Validation_TooShort;
    public static string PasswordMismatch => Resources.Default.Validation_PasswordMismatch;
}
