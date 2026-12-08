namespace Darp.Utils.Avalonia.Controls;

using System.Diagnostics.CodeAnalysis;

/// <summary> The buttons of a <see cref="ContentDialog"/> </summary>
public enum ContentDialogButton
{
    /// <summary> No button </summary>
    None,

    /// <summary> The primary button </summary>
    Primary,

    /// <summary> The secondary button </summary>
    Secondary,

    /// <summary> The close button </summary>
    Close,
}

/// <summary> How a <see cref="ContentDialog"/> was closed </summary>
public enum ContentDialogResult
{
    /// <summary> By the close button, escape or <see cref="ContentDialog.Hide"/> </summary>
    None,

    /// <summary> By the primary button </summary>
    Primary,

    /// <summary> By the secondary button </summary>
    Secondary,
}

/// <summary> The event data of a click on a button of a <see cref="ContentDialog"/> </summary>
public sealed class ContentDialogButtonClickEventArgs : EventArgs
{
    // Deferrals can be completed from any thread
    private readonly Lock _lock = new();
    private int _pendingDeferrals;
    private TaskCompletionSource? _deferralsCompleted;

    /// <summary> Set to true to keep the dialog open </summary>
    public bool Cancel { get; set; }

    /// <summary>
    /// Makes the dialog wait for asynchronous work of the handler before it decides whether to close.
    /// Complete the deferral when <see cref="Cancel"/> is set.
    /// </summary>
    /// <returns> The deferral to complete </returns>
    [SuppressMessage("Design", "CA1024:Use properties where appropriate", Justification = "Each call adds a deferral")]
    public ContentDialogButtonClickDeferral GetDeferral()
    {
        lock (_lock)
            _pendingDeferrals++;
        return new ContentDialogButtonClickDeferral(this);
    }

    internal void CompleteDeferral()
    {
        TaskCompletionSource? deferralsCompleted;
        lock (_lock)
        {
            if (--_pendingDeferrals > 0)
                return;
            deferralsCompleted = _deferralsCompleted;
        }
        deferralsCompleted?.TrySetResult();
    }

    internal Task WaitForDeferralsAsync()
    {
        lock (_lock)
        {
            if (_pendingDeferrals == 0)
                return Task.CompletedTask;
            _deferralsCompleted ??= new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            return _deferralsCompleted.Task;
        }
    }
}

/// <summary> Lets a <see cref="ContentDialog"/> wait for asynchronous work of a button click handler </summary>
public sealed class ContentDialogButtonClickDeferral
{
    private ContentDialogButtonClickEventArgs? _args;

    internal ContentDialogButtonClickDeferral(ContentDialogButtonClickEventArgs args) => _args = args;

    /// <summary> Signals that the handler is done. Further calls have no effect </summary>
    public void Complete() => Interlocked.Exchange(ref _args, null)?.CompleteDeferral();
}
