namespace Darp.Utils.Avalonia;

/// <summary> A ViewModel that loads its data asynchronously before its view is shown </summary>
public interface IAsyncInitializable
{
    /// <summary> Loads the data of the ViewModel </summary>
    /// <param name="cancellationToken"> Canceled when the view is closed before the data was loaded </param>
    /// <returns> A task that completes when the data was loaded </returns>
    public ValueTask InitializeAsync(CancellationToken cancellationToken);
}
