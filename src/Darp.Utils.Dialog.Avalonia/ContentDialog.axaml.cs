namespace Darp.Utils.Dialog.Avalonia;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Input;

/// <summary>
/// A dialog shown over a window with a title, content and up to three buttons, like the WinUI ContentDialog.
/// A button is shown when its text is set. Clicks are reported by <see cref="ButtonClick"/>, which decides whether to close.
/// Escape clicks the close button, or closes the dialog when there is none.
/// Enter clicks the default button, unless the focused control handles it, e.g. another button.
/// </summary>
internal sealed partial class ContentDialog : UserControl
{
    private ContentDialogHost? _host;

    public ContentDialog()
    {
        InitializeComponent();
        PrimaryButton.Click += (_, _) => OnButtonClick(ContentDialogButton.Primary);
        SecondaryButton.Click += (_, _) => OnButtonClick(ContentDialogButton.Secondary);
        CloseButton.Click += (_, _) => OnButtonClick(ContentDialogButton.Close);
        UpdateButtons();
    }

    /// <summary> Occurs when a button was clicked, also by escape or enter. The dialog stays open </summary>
    public event Action<ContentDialogButton>? ButtonClick;

    public string? Title
    {
        get => TitleBlock.Text;
        set => TitleBlock.Text = value;
    }

    public object? DialogContent
    {
        get => ContentHost.Content;
        set => ContentHost.Content = value;
    }

    /// <summary> The button that is highlighted and clicked by enter </summary>
    public ContentDialogButton DefaultButton
    {
        get;
        set
        {
            field = value;
            UpdateButtons();
        }
    }

    public bool IsClosingOnEscape { get; set; } = true;

    public Button? GetButton(ContentDialogButton button) =>
        button switch
        {
            ContentDialogButton.Primary => PrimaryButton,
            ContentDialogButton.Secondary => SecondaryButton,
            ContentDialogButton.Close => CloseButton,
            _ => null,
        };

    public void SetButtonText(ContentDialogButton button, string? text)
    {
        GetButton(button)?.Content = text;
        UpdateButtons();
    }

    /// <summary> Shows the dialog over a window until <see cref="Close"/> is called or the window closes </summary>
    /// <param name="topLevel"> The window to show the dialog over. Defaults to the active or main window </param>
    /// <returns> The result passed to <see cref="Close"/> </returns>
    public Task<ContentDialogResult> ShowAsync(TopLevel? topLevel)
    {
        if (_host is not null)
            throw new InvalidOperationException("The dialog is already shown");

        // Store the host before attaching, since an attach handler can close the dialog.
        _host = ContentDialogHost.GetOrCreate(topLevel);
        return _host.ShowAsync(this);
    }

    public void Close(ContentDialogResult result)
    {
        ContentDialogHost? host = _host;
        _host = null;
        host?.Close(this, result);
    }

    // The overlay layer places its children like a canvas. The dialog covers all of it
    protected override Size MeasureOverride(Size availableSize)
    {
        Size size = base.MeasureOverride(availableSize);
        return new Size(
            double.IsInfinity(availableSize.Width) ? size.Width : availableSize.Width,
            double.IsInfinity(availableSize.Height) ? size.Height : availableSize.Height
        );
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || _host is null)
            return;
        if (e.Key is Key.Tab && IsFocused)
        {
            // A control may have become focusable since the dialog took focus.
            e.Handled = true;
            FindTabStop(e.KeyModifiers)?.Focus(NavigationMethod.Tab, e.KeyModifiers);
        }
        else if (e.Key is Key.Escape && IsClosingOnEscape)
        {
            e.Handled = true;
            if (CloseButton.IsVisible)
                OnButtonClick(ContentDialogButton.Close);
            else
                Close(ContentDialogResult.None);
        }
        else if (e.Key is Key.Enter && GetButton(DefaultButton) is { IsEffectivelyEnabled: true, IsVisible: true })
        {
            e.Handled = true;
            OnButtonClick(DefaultButton);
        }
    }

    internal IInputElement? FindTabStop(KeyModifiers modifiers) =>
        modifiers.HasFlag(KeyModifiers.Shift)
            ? FocusManager.FindLastFocusableElement(DialogBox)
            : FocusManager.FindFirstFocusableElement(DialogBox);

    private void OnButtonClick(ContentDialogButton button)
    {
        if (_host is not null)
            ButtonClick?.Invoke(button);
    }

    // Prefer content, then the default button, then any available button. The dialog itself can handle Escape.
    internal IInputElement GetInitialFocus() =>
        FocusManager.FindFirstFocusableElement(ContentHost)
        ?? new[] { GetButton(DefaultButton), PrimaryButton, SecondaryButton, CloseButton }.FirstOrDefault(button =>
            button is { Focusable: true, IsEffectivelyEnabled: true, IsEffectivelyVisible: true }
        )
        ?? (IInputElement)this;

    // Like WinUI, the buttons share the width equally. A single button takes the right half
    private void UpdateButtons()
    {
        var count = 0;
        foreach (
            ContentDialogButton kind in (ContentDialogButton[])
                [ContentDialogButton.Primary, ContentDialogButton.Secondary, ContentDialogButton.Close]
        )
        {
            Button button = GetButton(kind)!;
            button.IsVisible = button.Content is string { Length: > 0 };
            button.Classes.Set("accent", kind == DefaultButton);
            count += button.IsVisible ? 1 : 0;
        }
        CommandSpace.IsVisible = count > 0;
        CommandSpace.Columns = Math.Max(count, 2);
        CommandSpace.FirstColumn = count == 1 ? 1 : 0;
    }
}
