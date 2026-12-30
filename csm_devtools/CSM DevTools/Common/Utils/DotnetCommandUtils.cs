using CSM_DevTools.Common.Builders;
using CSM_DevTools.Common.Models;
using CSM_DevTools.Common.Utils.Abstractions;

namespace CSM_DevTools.Common.Utils;

/// <summary>
///     Provide utilities for [dotnet] commands invokation.
/// </summary>
public class DotnetCommandUtils
    : IDotnetCommandUtils {

    /// <summary>
    ///     Solution access Lock.
    /// </summary>
    readonly SemaphoreSlim _solutionLock = new(1, 1);

    /// <summary>
    ///     Internal system command invoker.
    /// </summary>
    readonly SystemCommandInvokerBuilder CmdInvoker;

    /// <summary>
    ///     Creates a new instance.
    /// </summary>
    /// <param name="CmdInvoker">
    ///     Command invoker context to use.
    /// </param>
    public DotnetCommandUtils(SystemCommandInvokerBuilder? CmdInvoker = null) {
        this.CmdInvoker = CmdInvoker ?? new SystemCommandInvokerBuilder("dotnet");
    }

    /// <inheritdoc/>
    public SystemCommandOutput Build(string workingDir, List<string>? @params = null) {
        List<string> cmdParams = @params ?? [];
        string command = "build";
        if (cmdParams.Count != 0) {
            command += " -p:" + string.Join(" -p:", cmdParams);
        }

        return CmdInvoker.Invoke(command, workingDir);
    }

    /// <inheritdoc/>
    public SystemCommandOutput Restore(string workingDir) {
        return CmdInvoker.Invoke("restore", workingDir);
    }

    /// <inheritdoc/>
    public SystemCommandOutput EntityFrameworkMigrate(string workingDir, string comment, string? project = null) {

        if (string.IsNullOrWhiteSpace(comment)) {
            comment = $"AutoComment-{DateTime.UtcNow:dd_MM_yyyy}";
        }

        string command = $"ef migrations add \"{comment}\" --no-build";
        if (!string.IsNullOrWhiteSpace(project)) {
            command += $" --project \"{project}\"";
        }

        return CmdInvoker.Invoke(
                command,
                workingDir
            );
    }

    /// <inheritdoc/>
    public async Task<SystemCommandOutput> CreateProject(
            string projectName,
            string workingDir,
            bool linkToSolution = true,
            string projectType = "classlib",
            CancellationToken cancellationToken = default
    ) {
        SystemCommandOutput createOutput = CmdInvoker.Invoke(
            $"new {projectType} -n \"{projectName}\"",
            workingDirectory: workingDir
        );

        if (!linkToSolution || createOutput.ExitCode != 0)
            return createOutput;

        await _solutionLock.WaitAsync(cancellationToken);

        try {
            return CmdInvoker.Invoke(
                $"sln add \"{projectName}{Path.DirectorySeparatorChar}{projectName}.csproj\"",
                workingDirectory: workingDir
            );
        } finally {
            _solutionLock.Release();
        }
    }

    /// <inheritdoc/>
    public SystemCommandOutput Reference(string projectName, string reference, string workingDirectory, string referenceType = "reference") {
        string command = $"add \"{projectName}\" {referenceType} \"{reference}\"";

        return CmdInvoker.Invoke(command, workingDirectory);
    }
}
