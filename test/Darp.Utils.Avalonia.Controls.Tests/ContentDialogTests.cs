namespace Darp.Utils.Avalonia.Controls.Tests;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using Shouldly;

public sealed class ContentDialogTests
{
    [AvaloniaFact]
    public async Task ShowAsync_ShouldCoverWindowAndCenterDialog()
    {
        Window window = CreateWindow();
        var dialog = new ContentDialog { Title = "Title", PrimaryButtonText = "Ok" };

        Task<ContentDialogResult> task = Show(dialog, window);

        dialog.Bounds.Size.ShouldBe(window.ClientSize);
        Border box = dialog.GetVisualDescendants().OfType<Border>().Single(x => x.Name == "PART_Dialog");
        Rect bounds = GetBounds(box, window);
        bounds.Center.X.ShouldBe(window.ClientSize.Width / 2, tolerance: 1);
        bounds.Center.Y.ShouldBe(window.ClientSize.Height / 2, tolerance: 1);
        dialog.Hide();
        (await task).ShouldBe(ContentDialogResult.None);
        dialog.GetVisualParent().ShouldBeNull();
    }

    [AvaloniaTheory]
    [InlineData("PART_PrimaryButton", ContentDialogResult.Primary)]
    [InlineData("PART_SecondaryButton", ContentDialogResult.Secondary)]
    [InlineData("PART_CloseButton", ContentDialogResult.None)]
    public async Task ButtonClick_ShouldCloseWithResultOfButton(string buttonName, ContentDialogResult expected)
    {
        Window window = CreateWindow();
        var dialog = new ContentDialog
        {
            PrimaryButtonText = "Primary",
            SecondaryButtonText = "Secondary",
            CloseButtonText = "Close",
        };
        Task<ContentDialogResult> task = Show(dialog, window);

        Click(window, GetButton(dialog, buttonName));

        (await task).ShouldBe(expected);
    }

    [AvaloniaFact]
    public async Task ButtonClick_ShouldWaitForDeferralAndStayOpenWhenCanceled()
    {
        Window window = CreateWindow();
        var dialog = new ContentDialog { PrimaryButtonText = "Primary" };
        var cancel = true;
        var completion = new TaskCompletionSource();
        var clicks = 0;
        dialog.PrimaryButtonClick += async (_, args) =>
        {
            clicks++;
            ContentDialogButtonClickDeferral deferral = args.GetDeferral();
            await completion.Task;
            args.Cancel = cancel;
            deferral.Complete();
        };
        Task<ContentDialogResult> task = Show(dialog, window);
        Button button = GetButton(dialog, "PART_PrimaryButton");

        Click(window, button);
        Click(window, button);
        completion.SetResult();
        Dispatcher.UIThread.RunJobs();

        clicks.ShouldBe(1);
        task.IsCompleted.ShouldBeFalse();
        cancel = false;
        Click(window, button);
        (await task).ShouldBe(ContentDialogResult.Primary);
    }

    [AvaloniaFact]
    public async Task CloseButtonClick_WhilePrimaryClickIsPending_ShouldClose()
    {
        Window window = CreateWindow();
        var dialog = new ContentDialog { PrimaryButtonText = "Primary", CloseButtonText = "Close" };
        var completion = new TaskCompletionSource();
        dialog.PrimaryButtonClick += async (_, args) =>
        {
            ContentDialogButtonClickDeferral deferral = args.GetDeferral();
            await completion.Task;
            deferral.Complete();
        };
        Task<ContentDialogResult> task = Show(dialog, window);

        Click(window, GetButton(dialog, "PART_PrimaryButton"));
        Click(window, GetButton(dialog, "PART_CloseButton"));

        (await task).ShouldBe(ContentDialogResult.None);
        completion.SetResult();
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public async Task Escape_ShouldCloseLikeCloseButton()
    {
        Window window = CreateWindow();
        var dialog = new ContentDialog { CloseButtonText = "Close" };
        var cancel = true;
        dialog.CloseButtonClick += (_, args) => args.Cancel = cancel;
        Task<ContentDialogResult> task = Show(dialog, window);

        Press(window, Key.Escape, PhysicalKey.Escape);
        task.IsCompleted.ShouldBeFalse();
        cancel = false;
        Press(window, Key.Escape, PhysicalKey.Escape);

        (await task).ShouldBe(ContentDialogResult.None);
    }

    [AvaloniaFact]
    public async Task Escape_ShouldCloseDialogWithoutCloseButton()
    {
        Window window = CreateWindow();
        var dialog = new ContentDialog { PrimaryButtonText = "Primary" };
        Task<ContentDialogResult> task = Show(dialog, window);

        Press(window, Key.Escape, PhysicalKey.Escape);

        (await task).ShouldBe(ContentDialogResult.None);
    }

    [AvaloniaFact]
    public async Task Enter_ShouldClickEnabledDefaultButton()
    {
        Window window = CreateWindow();
        var textBox = new TextBox();
        var dialog = new ContentDialog
        {
            Content = textBox,
            PrimaryButtonText = "Primary",
            CloseButtonText = "Close",
            DefaultButton = ContentDialogButton.Primary,
            IsPrimaryButtonEnabled = false,
        };
        Task<ContentDialogResult> task = Show(dialog, window);
        textBox.IsFocused.ShouldBeTrue();

        Press(window, Key.Enter, PhysicalKey.Enter);
        task.IsCompleted.ShouldBeFalse();
        dialog.IsPrimaryButtonEnabled = true;
        Press(window, Key.Enter, PhysicalKey.Enter);

        (await task).ShouldBe(ContentDialogResult.Primary);
    }

    [AvaloniaFact]
    public async Task ShowAsync_ShouldFocusDefaultButtonWithoutFocusableContentAndRestoreFocus()
    {
        var previous = new Button();
        Window window = CreateWindow(previous);
        previous.Focus();
        var dialog = new ContentDialog
        {
            Content = "Message",
            PrimaryButtonText = "Primary",
            CloseButtonText = "Close",
            DefaultButton = ContentDialogButton.Close,
        };
        Task<ContentDialogResult> task = Show(dialog, window);

        GetButton(dialog, "PART_CloseButton").IsFocused.ShouldBeTrue();
        GetButton(dialog, "PART_CloseButton").Classes.ShouldContain("accent");
        GetButton(dialog, "PART_PrimaryButton").Classes.ShouldNotContain("accent");
        dialog.Hide();
        await task;
        previous.IsFocused.ShouldBeTrue();
    }

    [AvaloniaFact]
    public void Buttons_ShouldShareWidthAndPutSingleButtonRight()
    {
        Window window = CreateWindow();
        var dialog = new ContentDialog { PrimaryButtonText = "Primary" };
        _ = Show(dialog, window);
        UniformGrid commandSpace = dialog.GetVisualDescendants().OfType<UniformGrid>().Single();
        Button primary = GetButton(dialog, "PART_PrimaryButton");

        GetButton(dialog, "PART_SecondaryButton").IsVisible.ShouldBeFalse();
        GetButton(dialog, "PART_CloseButton").IsVisible.ShouldBeFalse();
        GetBounds(primary, commandSpace).X.ShouldBeGreaterThan(commandSpace.Bounds.Width / 2);

        dialog.SecondaryButtonText = "Secondary";
        dialog.CloseButtonText = "Close";
        window.UpdateLayout();
        GetBounds(primary, commandSpace).X.ShouldBe(0);
        primary.Bounds.Width.ShouldBe(GetButton(dialog, "PART_CloseButton").Bounds.Width, tolerance: 1);
        dialog.Hide();
    }

    [AvaloniaFact]
    public void ShowAsync_ShouldThrowWhenAlreadyShown()
    {
        Window window = CreateWindow();
        var dialog = new ContentDialog();
        _ = Show(dialog, window);

        Should.Throw<InvalidOperationException>(() => dialog.ShowAsync(window));
        dialog.Hide();
    }

    [AvaloniaFact]
    public async Task Escape_ShouldCloseDialogWithoutButtons()
    {
        var previous = new Button();
        Window window = CreateWindow(previous);
        previous.Focus();
        var dialog = new ContentDialog { Content = "Message" };
        Task<ContentDialogResult> task = Show(dialog, window);

        // Nothing in the dialog can take focus, so the dialog takes it and keeps it off the window
        dialog.IsFocused.ShouldBeTrue();
        Press(window, Key.Escape, PhysicalKey.Escape);

        (await task).ShouldBe(ContentDialogResult.None);
        previous.IsFocused.ShouldBeTrue();
    }

    [AvaloniaFact]
    public async Task ClosingWindow_ShouldCloseDialog()
    {
        Window window = CreateWindow();
        var dialog = new ContentDialog { PrimaryButtonText = "Primary" };
        Task<ContentDialogResult> task = Show(dialog, window);

        window.Close();
        Dispatcher.UIThread.RunJobs();

        task.IsCompleted.ShouldBeTrue();
        (await task).ShouldBe(ContentDialogResult.None);
    }

    [AvaloniaFact]
    public async Task Hide_WhileAttaching_ShouldCloseDialog()
    {
        Window window = CreateWindow();
        var dialog = new ContentDialog { PrimaryButtonText = "Primary" };
        dialog.AttachedToVisualTree += (_, _) => dialog.Hide();

        Task<ContentDialogResult> task = Show(dialog, window);

        (await task).ShouldBe(ContentDialogResult.None);
        dialog.GetVisualParent().ShouldBeNull();
    }

    [AvaloniaFact]
    public async Task ButtonClick_AfterReshow_ShouldNotWaitForDeferralOfEarlierShow()
    {
        Window window = CreateWindow();
        var dialog = new ContentDialog { PrimaryButtonText = "Primary" };
        var completion = new TaskCompletionSource();
        var clicks = 0;
        dialog.PrimaryButtonClick += async (_, args) =>
        {
            if (++clicks > 1)
                return;
            ContentDialogButtonClickDeferral deferral = args.GetDeferral();
            await completion.Task;
            deferral.Complete();
        };
        Task<ContentDialogResult> first = Show(dialog, window);
        Click(window, GetButton(dialog, "PART_PrimaryButton"));
        dialog.Hide();
        (await first).ShouldBe(ContentDialogResult.None);

        Task<ContentDialogResult> second = Show(dialog, window);
        Click(window, GetButton(dialog, "PART_PrimaryButton"));

        clicks.ShouldBe(2);
        (await second).ShouldBe(ContentDialogResult.Primary);
        // The deferral of the first show does not close the second one
        completion.SetResult();
        Dispatcher.UIThread.RunJobs();
    }

    [Fact]
    public async Task Deferrals_CompletedFromOtherThreads_ShouldCompleteOnce()
    {
        var args = new ContentDialogButtonClickEventArgs();
        ContentDialogButtonClickDeferral[] deferrals = Enumerable
            .Range(0, 100)
            .Select(_ => args.GetDeferral())
            .ToArray();
        Task waiting = args.WaitForDeferralsAsync();

        await Task.WhenAll(
            deferrals.Select(deferral =>
                Task.Run(() =>
                {
                    deferral.Complete();
                    deferral.Complete();
                })
            )
        );

        await waiting.WaitAsync(TimeSpan.FromSeconds(5));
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

    private static Button GetButton(ContentDialog dialog, string name) =>
        dialog.GetVisualDescendants().OfType<Button>().Single(x => x.Name == name);

    private static Rect GetBounds(Visual visual, Visual relativeTo) =>
        new Rect(visual.Bounds.Size).TransformToAABB(visual.TransformToVisual(relativeTo).ShouldNotBeNull());

    private static void Click(Window window, Visual target)
    {
        Point center = GetBounds(target, window).Center;
        window.MouseDown(center, MouseButton.Left);
        window.MouseUp(center, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    private static void Press(Window window, Key key, PhysicalKey physicalKey)
    {
        window.KeyPress(key, RawInputModifiers.None, physicalKey, null);
        window.KeyRelease(key, RawInputModifiers.None, physicalKey, null);
        Dispatcher.UIThread.RunJobs();
    }
}
