namespace Darp.Utils.Dialog.Avalonia.DialogData;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Interactivity;
using global::Avalonia.Threading;

/// <summary> The view of a <see cref="Darp.Utils.Dialog.DialogData.UsernamePasswordViewModel"/> </summary>
internal sealed partial class UsernamePasswordView : UserControl
{
    public UsernamePasswordView()
    {
        InitializeComponent();
        UsernameStep.PropertyChanged += OnStepPropertyChanged;
        PasswordStep.PropertyChanged += OnStepPropertyChanged;
    }

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        FocusInput();
    }

    // Each step focuses its input when it is shown
    private void OnStepPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == IsVisibleProperty && e.NewValue is true && IsLoaded)
            Dispatcher.UIThread.Post(FocusInput);
    }

    private void FocusInput() => (PasswordStep.IsVisible ? PasswordTextBox : UsernameTextBox).Focus();
}
