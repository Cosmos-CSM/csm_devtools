using CSM_DevTools.Common.Models;

namespace CSM_DevTools.Common.Utils.Abstractions;


/// <summary>
///     Represents workspace utilities provider.
/// </summary>
public interface IWorkspaceUtils {

    /// <summary>
    ///     Gets the given <paramref name="workingDir"/> immediate solution directory.
    /// </summary>
    /// <param name="workingDir">
    ///     Working directory to calcualte immediate solution directory.
    /// </param>
    /// <returns>
    ///     Solution directory found.
    /// </returns>
    string? GetSolutionDirectory(string workingDir);

    /// <summary>
    ///     Gets the given <paramref name="workspaceDir"/> database scoped projects.
    /// </summary>
    /// <param name="workspaceDir">
    ///     Workspace directory
    /// </param>
    /// <returns>
    ///     Solution database projects.
    /// </returns>
    DatabaseProjectMetadata[] GetDatabaseProjects(string workspaceDir);
}
