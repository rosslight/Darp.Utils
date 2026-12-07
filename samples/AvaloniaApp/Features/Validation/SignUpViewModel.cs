namespace AvaloniaApp.Features.Validation;

using System.ComponentModel.DataAnnotations;
using AvaloniaApp.Localization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Darp.MvvmValidator;
using Darp.Utils.Avalonia;

/// <summary> A form validated by source generated code, without reflection </summary>
public sealed partial class SignUpViewModel : ValidatingObservableObject, IViewModelBase
{
    public SignUpViewModel() =>
        // Messages are localized when they are created, so they are created again in the new language
        I18N.CultureChanged += (_, _) =>
        {
            foreach (
                string property in (string[])
                    [nameof(UserName), nameof(Email), nameof(Password), nameof(ConfirmPassword)]
            )
                RevalidateIfValidated(property);
            OnPropertyChanged(nameof(Result));
        };

    public Resources I18N { get; } = Resources.Default;

    [ObservableProperty]
    [Required(
        ErrorMessageResourceType = typeof(ValidationMessages),
        ErrorMessageResourceName = nameof(ValidationMessages.Required)
    )]
    public partial string? UserName { get; set; }

    [ObservableProperty]
    [Required(
        ErrorMessageResourceType = typeof(ValidationMessages),
        ErrorMessageResourceName = nameof(ValidationMessages.Required)
    )]
    [EmailAddress(
        ErrorMessageResourceType = typeof(ValidationMessages),
        ErrorMessageResourceName = nameof(ValidationMessages.InvalidEmail)
    )]
    public partial string? Email { get; set; }

    [ObservableProperty]
    [Required(
        ErrorMessageResourceType = typeof(ValidationMessages),
        ErrorMessageResourceName = nameof(ValidationMessages.Required)
    )]
    [MinLength(
        8,
        ErrorMessageResourceType = typeof(ValidationMessages),
        ErrorMessageResourceName = nameof(ValidationMessages.TooShort)
    )]
    public partial string? Password { get; set; }

    [ObservableProperty]
    [Compare(
        nameof(Password),
        ErrorMessageResourceType = typeof(ValidationMessages),
        ErrorMessageResourceName = nameof(ValidationMessages.PasswordMismatch)
    )]
    public partial string? ConfirmPassword { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Result))]
    public partial string? SignedUpUserName { get; set; }

    public string? Result => SignedUpUserName is null ? null : I18N.FormatValidation_SignedUp(SignedUpUserName);

    [RelayCommand]
    private void SignUp()
    {
        // Fields that were never edited are not validated yet. Errors disable the button until they are fixed
        ValidateAllProperties();
        SignedUpUserName = HasErrors ? null : UserName;
    }
}
