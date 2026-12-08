namespace Darp.Utils.Dialog.Avalonia.DialogData;

using System.ComponentModel;
using Darp.Utils.Dialog.DialogData;
using global::Avalonia.Controls;
using global::Avalonia.Interactivity;
using global::Avalonia.Threading;

/// <summary> The view of a <see cref="UsernamePasswordViewModel"/> </summary>
internal sealed partial class UsernamePasswordView : UserControl
{
    private UsernamePasswordViewModel? _viewModel;

    public UsernamePasswordView() => InitializeComponent();

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        FocusInput();
    }

    // Each step focuses its input
    protected override void OnDataContextChanged(EventArgs e)
    {
        _viewModel?.PropertyChanged -= OnViewModelPropertyChanged;
        _viewModel = DataContext as UsernamePasswordViewModel;
        _viewModel?.PropertyChanged += OnViewModelPropertyChanged;
        base.OnDataContextChanged(e);
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(UsernamePasswordViewModel.Step))
            Dispatcher.UIThread.Post(FocusInput);
    }

    private void FocusInput()
    {
        if (_viewModel?.Step is UsernamePasswordStep.RequestPassword)
            PasswordTextBox.Focus();
        else
            UsernameTextBox.Focus();
    }
}
