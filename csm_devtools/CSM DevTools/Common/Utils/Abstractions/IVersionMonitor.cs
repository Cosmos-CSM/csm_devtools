namespace CSM_DevTools.Common.Utils.Abstractions;

/// <summary>
///     Represents a version monitor utilities.
/// </summary>
public interface IVersionMonitor {

    /// <summary>
    ///     Gets the current tool runtime version.
    /// </summary>
    /// <param name="cancellationToken">
    ///     Asynchronous cancellation token.
    /// </param>
    /// <returns>
    ///     Version.
    /// </returns>
    Task<string> GetRuntimeVersion(CancellationToken? cancellationToken = null);

    /// <summary>
    ///     Gets the latest release tool version.
    /// </summary>
    /// <param name="cancellationToken">
    ///     Asynchronous cancellation token.
    /// </param>
    /// <returns>
    ///     Version
    /// </returns>
    Task<string> GetReleaseVersion(CancellationToken? cancellationToken = null);

    /// <summary>
    ///     Enforces that the current tool version is the latest available one, notifying through the console about available updates.
    /// </summary>
    /// <param name="cancellationToken">
    ///     Asynchronous cancellation token.
    /// </param>
    Task EnforceToolVersion(CancellationToken? cancellationToken = null);
}
