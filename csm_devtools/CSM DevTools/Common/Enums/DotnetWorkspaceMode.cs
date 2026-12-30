namespace CSM_DevTools.Common.Enums;

/// <summary>
///     Represents available .Net workspace modes.
/// </summary>
public enum DotnetWorkspaceMode {
    /// <summary>
    ///     For workspaces scoped to a single project.
    /// </summary>
    PROJECT,

    /// <summary>
    ///     For workspaces scoped to solutions, a group of projects.
    /// </summary>
    SOLUTION,
}
