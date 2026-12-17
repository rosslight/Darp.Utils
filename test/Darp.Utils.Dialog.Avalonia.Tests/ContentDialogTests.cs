namespace Darp.Utils.Dialog.Avalonia.Tests;

using global::Avalonia;
using Darp.Utils.Dialog.DialogData;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.Layout;
using global::Avalonia.Styling;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using Shouldly;

public sealed class ContentDialogTests
{
    [AvaloniaFact]
    public async Task ShowAsync_ShouldCoverWindowAndCenterDialog()
    {
        Window window = CreateWindow();
        var dialog = new ContentDialog { Title = "Title" };
        dialog.SetButtonText(ContentDialogButton.Primary, "Ok");

        Task<ContentDialogResult> task = Show(dialog, window);

        dialog.Bounds.Size.ShouldBe(window.ClientSize);
        Rect bounds = GetBounds(dialog.DialogBox, window);
        bounds.Center.X.ShouldBe(window.ClientSize.Width / 2, tolerance: 1);
        bounds.Center.Y.ShouldBe(window.ClientSize.Height / 2, tolerance: 1);
        dialog.Close(ContentDialogResult.Secondary);
        (await task).ShouldBe(ContentDialogResult.Secondary);
        dialog.GetVisualParent().ShouldBeNull();
    }

    [AvaloniaFact]
    public async Task ShowAsync_WithMarginOnOverlayLayer_ShouldKeepRestOfWindowUsable()
    {
        var clicks = 0;
        var button = new Button { Content = "Outside", VerticalAlignment = VerticalAlignment.Top };
        button.Click += (_, _) => clicks++;
        Window window = CreateWindow(button);
        // An app can keep e.g. its title bar usable by moving the overlay layer away from it
        window.Styles.Add(
            new Style(x => x.OfType<VisualLayerManager>().Child().OfType<Panel>().Child().OfType<OverlayLayer>())
            {
                Setters = { new Setter(Layoutable.MarginProperty, new Thickness(0, 44, 0, 40)) },
            }
        );
        ContentDialog dialog = CreateDialog("Primary");
        Task<ContentDialogResult> task = Show(dialog, window);

        Rect bounds = GetBounds(dialog, window);
        bounds.ShouldBe(new Rect(0, 44, window.ClientSize.Width, window.ClientSize.Height - 84));
        GetBounds(dialog.DialogBox, window).Center.Y.ShouldBe(bounds.Center.Y, tolerance: 1);
        Click(window, button);
        clicks.ShouldBe(1);
        task.IsCompleted.ShouldBeFalse();
        dialog.Close(ContentDialogResult.None);
        await task;
    }

    [AvaloniaFact]
    public void ShowAsync_WhenWindowShrinks_ShouldKeepScrollingInsideContent()
    {
        Window window = CreateWindow();
        var viewer = new ScrollViewer { Content = new Border { Height = 2000 } };
        ContentDialog dialog = CreateDialog("Ok");
        dialog.Title = "Title";
        dialog.DialogContent = viewer;
        _ = Show(dialog, window);

        double height = viewer.Viewport.Height;
        height.ShouldBeGreaterThan(0);
        height.ShouldBeLessThan(viewer.Extent.Height);
        window.Height = 360;
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();

        viewer.Viewport.Height.ShouldBeGreaterThan(0);
        viewer.Viewport.Height.ShouldBeLessThan(height);
        dialog.Close(ContentDialogResult.None);
    }

    [AvaloniaFact]
    public void ShowAsync_WithLongMessage_ShouldScrollOnlyTheMessage()
    {
        Window window = CreateWindow();
        ContentDialog dialog = CreateDialog("Ok");
        dialog.Title = "Details";
        dialog.DialogContent = new MessageBoxViewModel { Message = string.Join("\n", Enumerable.Repeat("Line", 100)) };
        _ = Show(dialog, window);

        var viewer = dialog.ContentHost.GetVisualDescendants().OfType<ScrollViewer>().Single();
        viewer.Viewport.Height.ShouldBeGreaterThan(0);
        viewer.Extent.Height.ShouldBeGreaterThan(viewer.Viewport.Height);
        dialog.Close(ContentDialogResult.None);
    }

    [AvaloniaFact]
    public void ShowAsync_WithWideContent_ShouldLimitWidthLikeWinUI()
    {
        Window window = CreateWindow();
        var dialog = new ContentDialog { DialogContent = new Border { Width = 1000 } };

        Show(dialog, window);

        dialog.DialogBox.Bounds.Width.ShouldBe(548);
        dialog.Close(ContentDialogResult.None);
    }

    [AvaloniaTheory]
    [InlineData("MinWidth", 400, 1, 1)]
    [InlineData("MaxWidth", 700, 1000, 1)]
    [InlineData("MinHeight", 400, 1, 1)]
    [InlineData("MaxHeight", 300, 1, 1000)]
    public void ShowAsync_WithStyle_ShouldOverrideSize(
        string size,
        double styleValue,
        double contentWidth,
        double contentHeight
    )
    {
        StyledProperty<double> property = size switch
        {
            "MinWidth" => Layoutable.MinWidthProperty,
            "MaxWidth" => Layoutable.MaxWidthProperty,
            "MinHeight" => Layoutable.MinHeightProperty,
            _ => Layoutable.MaxHeightProperty,
        };
        Window window = CreateWindow();
        window.Styles.Add(
            new Style(x => x.OfType<ContentDialogBox>()) { Setters = { new Setter(property, styleValue) } }
        );
        var dialog = new ContentDialog
        {
            DialogContent = new Border { Width = contentWidth, Height = contentHeight },
        };

        Show(dialog, window);

        Size bounds = dialog.DialogBox.Bounds.Size;
        (size.EndsWith("Width", StringComparison.Ordinal) ? bounds.Width : bounds.Height).ShouldBe(styleValue);
        dialog.Close(ContentDialogResult.None);
    }

    [AvaloniaTheory]
    [InlineData(ContentDialogButton.Primary)]
    [InlineData(ContentDialogButton.Secondary)]
    [InlineData(ContentDialogButton.Close)]
    public void ButtonClick_ShouldReportButtonAndStayOpen(ContentDialogButton button)
    {
        Window window = CreateWindow();
        ContentDialog dialog = CreateDialog("Primary", "Secondary", "Close");
        var clicks = new List<ContentDialogButton>();
        dialog.ButtonClick += clicks.Add;
        Task<ContentDialogResult> task = Show(dialog, window);

        Click(window, dialog.GetButton(button).ShouldNotBeNull());

        clicks.ShouldBe([button]);
        task.IsCompleted.ShouldBeFalse();
        dialog.Close(ContentDialogResult.None);
    }

    [AvaloniaFact]
    public void Tab_AfterClickingBackdrop_ShouldContinueFromFocusedControl()
    {
        Window window = CreateWindow(new Button());
        var input = new TextBox();
        ContentDialog dialog = CreateDialog("Primary", closeText: "Close");
        dialog.DialogContent = input;
        Task<ContentDialogResult> task = Show(dialog, window);
        input.IsFocused.ShouldBeTrue();

        Click(window, new Point(20, 20));
        Press(window, Key.Tab, PhysicalKey.Tab);
        dialog.PrimaryButton.IsFocused.ShouldBeTrue();

        Click(window, new Point(20, 20));
        dialog.PrimaryButton.IsFocused.ShouldBeTrue();
        Press(window, Key.Tab, PhysicalKey.Tab, RawInputModifiers.Shift);
        input.IsFocused.ShouldBeTrue();
        Press(window, Key.Tab, PhysicalKey.Tab, RawInputModifiers.Shift);
        dialog.CloseButton.IsFocused.ShouldBeTrue();
        task.IsCompleted.ShouldBeFalse();
        dialog.Close(ContentDialogResult.None);
    }

    [AvaloniaTheory]
    [InlineData(RawInputModifiers.None, ContentDialogButton.Primary)]
    [InlineData(RawInputModifiers.Shift, ContentDialogButton.Close)]
    public void Tab_WhenButtonsBecomeEnabled_ShouldEnterDialogInTabOrder(
        RawInputModifiers modifiers,
        ContentDialogButton expected
    )
    {
        Window window = CreateWindow(new Button());
        ContentDialog dialog = CreateDialog("Primary", closeText: "Close");
        dialog.PrimaryButton.IsEnabled = false;
        dialog.CloseButton.IsEnabled = false;
        _ = Show(dialog, window);
        dialog.IsFocused.ShouldBeTrue();

        dialog.PrimaryButton.IsEnabled = true;
        dialog.CloseButton.IsEnabled = true;
        Press(window, Key.Tab, PhysicalKey.Tab, modifiers);
        dialog.GetButton(expected).ShouldNotBeNull().IsFocused.ShouldBeTrue();
        dialog.Close(ContentDialogResult.None);
    }

    [AvaloniaFact]
    public void Tab_WhenFocusedButtonIsDisabled_ShouldReachRemainingButton()
    {
        Window window = CreateWindow(new Button());
        ContentDialog dialog = CreateDialog("Primary", closeText: "Close");
        _ = Show(dialog, window);
        dialog.PrimaryButton.IsFocused.ShouldBeTrue();

        dialog.PrimaryButton.IsEnabled = false;
        Dispatcher.UIThread.RunJobs();
        Press(window, Key.Tab, PhysicalKey.Tab);

        dialog.CloseButton.IsFocused.ShouldBeTrue();
        dialog.Close(ContentDialogResult.None);
    }

    [AvaloniaFact]
    public void Tab_WhenFocusedContentIsReplaced_ShouldReachNewContent()
    {
        Window window = CreateWindow(new Button());
        var input = new TextBox();
        ContentDialog dialog = CreateDialog("Primary");
        dialog.DialogContent = input;
        _ = Show(dialog, window);
        input.IsFocused.ShouldBeTrue();

        var replacement = new TextBox();
        dialog.DialogContent = replacement;
        Dispatcher.UIThread.RunJobs();
        Press(window, Key.Tab, PhysicalKey.Tab);

        replacement.IsFocused.ShouldBeTrue();
        dialog.Close(ContentDialogResult.None);
    }

    [AvaloniaFact]
    public async Task Escape_WhenOnlyButtonIsDisabled_ShouldCloseDialogAndRestoreFocus()
    {
        var previous = new Button();
        Window window = CreateWindow(previous);
        previous.Focus();
        ContentDialog dialog = CreateDialog("Primary");
        Task<ContentDialogResult> task = Show(dialog, window);

        dialog.PrimaryButton.IsEnabled = false;
        Dispatcher.UIThread.RunJobs();
        Press(window, Key.Escape, PhysicalKey.Escape);

        task.IsCompleted.ShouldBeTrue();
        (await task).ShouldBe(ContentDialogResult.None);
        previous.IsFocused.ShouldBeTrue();
    }

    [AvaloniaFact]
    public void ShowAsync_WhenAnotherWindowIsActivated_ShouldLeaveFocusInThatWindow()
    {
        Window window = CreateWindow();
        ContentDialog dialog = CreateDialog("Primary");
        _ = Show(dialog, window);
        dialog.PrimaryButton.IsFocused.ShouldBeTrue();

        Window other = CreateWindow(new Button());
        other.Activate();
        Dispatcher.UIThread.RunJobs();
        other.IsActive.ShouldBeTrue();
        dialog.IsKeyboardFocusWithin.ShouldBeFalse();
        other.Close();
        dialog.Close(ContentDialogResult.None);
    }

    [AvaloniaFact]
    public void Tab_WithoutFocusableContentOrButtons_ShouldStayOnDialog()
    {
        Window window = CreateWindow(new Button());
        var dialog = new ContentDialog { DialogContent = "Message" };
        _ = Show(dialog, window);

        Press(window, Key.Tab, PhysicalKey.Tab);
        dialog.IsFocused.ShouldBeTrue();
        Press(window, Key.Tab, PhysicalKey.Tab, RawInputModifiers.Shift);
        dialog.IsFocused.ShouldBeTrue();
        dialog.Close(ContentDialogResult.None);
    }

    [AvaloniaFact]
    public void Escape_ShouldClickCloseButton()
    {
        Window window = CreateWindow();
        ContentDialog dialog = CreateDialog("Primary", closeText: "Close");
        var clicks = new List<ContentDialogButton>();
        dialog.ButtonClick += clicks.Add;
        Task<ContentDialogResult> task = Show(dialog, window);

        Press(window, Key.Escape, PhysicalKey.Escape);

        clicks.ShouldBe([ContentDialogButton.Close]);
        task.IsCompleted.ShouldBeFalse();
        dialog.Close(ContentDialogResult.None);
    }

    [AvaloniaFact]
    public async Task Escape_ShouldCloseDialogWithoutButtons()
    {
        var previous = new Button();
        Window window = CreateWindow(previous);
        previous.Focus();
        var dialog = new ContentDialog { DialogContent = "Message" };
        Task<ContentDialogResult> task = Show(dialog, window);

        // Nothing in the dialog can take focus, so the dialog takes it and keeps it off the window
        dialog.IsFocused.ShouldBeTrue();
        Press(window, Key.Escape, PhysicalKey.Escape);

        (await task).ShouldBe(ContentDialogResult.None);
        previous.IsFocused.ShouldBeTrue();
    }

    [AvaloniaFact]
    public void Enter_ShouldClickEnabledDefaultButton()
    {
        Window window = CreateWindow();
        var textBox = new TextBox();
        ContentDialog dialog = CreateDialog("Primary", closeText: "Close");
        dialog.DialogContent = textBox;
        dialog.DefaultButton = ContentDialogButton.Primary;
        dialog.PrimaryButton.IsEnabled = false;
        var clicks = new List<ContentDialogButton>();
        dialog.ButtonClick += clicks.Add;
        _ = Show(dialog, window);
        textBox.IsFocused.ShouldBeTrue();

        Press(window, Key.Enter, PhysicalKey.Enter);
        clicks.ShouldBeEmpty();
        dialog.PrimaryButton.IsEnabled = true;
        Press(window, Key.Enter, PhysicalKey.Enter);

        clicks.ShouldBe([ContentDialogButton.Primary]);
        dialog.Close(ContentDialogResult.None);
    }

    [AvaloniaFact]
    public async Task ShowAsync_ShouldFocusDefaultButtonWithoutFocusableContentAndRestoreFocus()
    {
        var previous = new Button();
        Window window = CreateWindow(previous);
        previous.Focus();
        ContentDialog dialog = CreateDialog("Primary", closeText: "Close");
        dialog.DialogContent = "Message";
        dialog.DefaultButton = ContentDialogButton.Close;
        Task<ContentDialogResult> task = Show(dialog, window);

        dialog.CloseButton.IsFocused.ShouldBeTrue();
        dialog.CloseButton.Classes.ShouldContain("accent");
        dialog.PrimaryButton.Classes.ShouldNotContain("accent");
        dialog.Close(ContentDialogResult.None);
        await task;
        previous.IsFocused.ShouldBeTrue();
    }

    [AvaloniaFact]
    public void Buttons_ShouldShareWidthAndPutSingleButtonRight()
    {
        Window window = CreateWindow();
        ContentDialog dialog = CreateDialog("Primary");
        _ = Show(dialog, window);

        dialog.SecondaryButton.IsVisible.ShouldBeFalse();
        dialog.CloseButton.IsVisible.ShouldBeFalse();
        GetBounds(dialog.PrimaryButton, dialog.CommandSpace)
            .X.ShouldBeGreaterThan(dialog.CommandSpace.Bounds.Width / 2);

        dialog.SetButtonText(ContentDialogButton.Secondary, "Secondary");
        dialog.SetButtonText(ContentDialogButton.Close, "Close");
        window.UpdateLayout();
        GetBounds(dialog.PrimaryButton, dialog.CommandSpace).X.ShouldBe(0);
        dialog.PrimaryButton.Bounds.Width.ShouldBe(dialog.CloseButton.Bounds.Width, tolerance: 1);
        dialog.Close(ContentDialogResult.None);
    }

    [AvaloniaFact]
    public async Task ClosingWindow_ShouldCloseDialog()
    {
        Window window = CreateWindow();
        ContentDialog dialog = CreateDialog("Primary");
        Task<ContentDialogResult> task = Show(dialog, window);

        window.Close();
        Dispatcher.UIThread.RunJobs();

        task.IsCompleted.ShouldBeTrue();
        (await task).ShouldBe(ContentDialogResult.None);
    }

    [AvaloniaFact]
    public async Task Close_WhileAttaching_ShouldCloseDialog()
    {
        Window window = CreateWindow();
        ContentDialog dialog = CreateDialog("Primary");
        dialog.AttachedToVisualTree += (_, _) => dialog.Close(ContentDialogResult.None);

        Task<ContentDialogResult> task = Show(dialog, window);

        (await task).ShouldBe(ContentDialogResult.None);
        dialog.GetVisualParent().ShouldBeNull();
    }

    [AvaloniaFact]
    public void ShowAsync_ShouldThrowWhenAlreadyShown()
    {
        Window window = CreateWindow();
        var dialog = new ContentDialog();
        _ = Show(dialog, window);

        Should.Throw<InvalidOperationException>(() => dialog.ShowAsync(window));
        dialog.Close(ContentDialogResult.None);
    }

    private static ContentDialog CreateDialog(
        string? primaryText,
        string? secondaryText = null,
        string? closeText = null
    )
    {
        var dialog = new ContentDialog();
        dialog.SetButtonText(ContentDialogButton.Primary, primaryText);
        dialog.SetButtonText(ContentDialogButton.Secondary, secondaryText);
        dialog.SetButtonText(ContentDialogButton.Close, closeText);
        return dialog;
    }

    private static Window CreateWindow(Control? content = null)
    {
        var window = new Window
        {
            Width = 800,
            Height = 600,
            Content = content,
        };
        window.Show();
        return window;
    }

    private static Task<ContentDialogResult> Show(ContentDialog dialog, Window window)
    {
        Task<ContentDialogResult> task = dialog.ShowAsync(window);
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        return task;
    }

    private static Rect GetBounds(Visual visual, Visual relativeTo) =>
        new Rect(visual.Bounds.Size).TransformToAABB(visual.TransformToVisual(relativeTo).ShouldNotBeNull());

    private static void Click(Window window, Visual target) => Click(window, GetBounds(target, window).Center);

    private static void Click(Window window, Point point)
    {
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    private static void Press(
        Window window,
        Key key,
        PhysicalKey physicalKey,
        RawInputModifiers modifiers = RawInputModifiers.None
    )
    {
        window.KeyPress(key, modifiers, physicalKey, null);
        window.KeyRelease(key, modifiers, physicalKey, null);
        Dispatcher.UIThread.RunJobs();
    }
}
