namespace AvaloniaApp;

using Avalonia.Controls;
using AvaloniaApp.Features.Dialogs;
using AvaloniaApp.Features.Scrolling;
using AvaloniaApp.Features.Settings;
using AvaloniaApp.Features.Validation;
using Darp.Utils.Avalonia;

public class ViewLocator : ViewLocatorBase<IViewModelBase>
{
    protected override Control? Build(IViewModelBase viewModel) =>
        viewModel switch
        {
            SettingsViewModel vm => new SettingsView { ViewModel = vm },
            ScrollingViewModel vm => new ScrollingView { ViewModel = vm },
            SignUpViewModel vm => new ValidationView { ViewModel = vm },
            DialogsViewModel vm => new DialogsView { ViewModel = vm },
            _ => null,
        };
}
