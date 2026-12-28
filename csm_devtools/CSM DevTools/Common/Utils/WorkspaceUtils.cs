using System.IO.Abstractions;

using CSharp_Database_Extension.Abstractions.Interfaces;

using CSharp_Extension.Common.Utils.Abstractions.Interfaces;
using CSharp_Extension.Errors;

using CSM_DevTools.Common.Enums;
using CSM_DevTools.Common.Models;
using CSM_DevTools.Common.Utils.Abstractions;

namespace CSM_DevTools.Common.Utils;


/// <inheritdoc cref="IWorkspaceUtils"/>
public class WorkspaceUtils
    : IWorkspaceUtils {

    /// <summary>
    ///     File system access.
    /// </summary>
    readonly IFileSystem _fileSys;

    /// <summary>
    ///     Plugin utilities.
    /// </summary>
    readonly IPluginUtils _pluginUtils;

    /// <summary>
    ///     .Net commands Utils.
    /// </summary>
    readonly IDotnetCommandUtils _dotnetCommandUtils;

    /// <summary>
    ///     Console utilities.
    /// </summary>
    readonly IConsoleUtils? _consoleUtils;

    /// <summary>
    ///     Creates a new instance.
    /// </summary>
    /// <param name="fileSys">
    ///     File system.
    /// </param>
    /// <param name="consoleUtils">
    ///     Console utilities.
    /// </param>
    /// <param name="dotnetCommandUtils">
    ///     .Net commands utils.
    /// </param>
    /// <param name="pluginUtils">
    ///     Plugin utilities.
    /// </param>
    public WorkspaceUtils(
            IFileSystem fileSys,
            IPluginUtils pluginUtils,
            IDotnetCommandUtils dotnetCommandUtils,
            IConsoleUtils? consoleUtils = null
        ) {

        _fileSys = fileSys;
        _pluginUtils = pluginUtils;
        _consoleUtils = consoleUtils;
        _dotnetCommandUtils = dotnetCommandUtils;
    }

    /// <inheritdoc/>
    public DatabaseProjectMetadata[] GetDatabaseProjects(string workspaceDir) {
        DotnetWorkspaceMode workspaceMode = GetMode(workspaceDir, out string metadataFilePath, out string workspaceFolder);

        string[] prjFiles = workspaceMode switch {
            DotnetWorkspaceMode.PROJECT => [metadataFilePath],
            DotnetWorkspaceMode.SOLUTION => _fileSys.Directory.GetFiles(workspaceFolder, "*.csproj", SearchOption.AllDirectories),
            _ => throw new NotImplementedException("Undeterminated workspace mode"),
        };

        List<DatabaseProjectMetadata> workspaceDbPrjs = [];
        foreach (string prjFile in prjFiles) {
            //Getting project directory
            string? prjFolder = _fileSys.Path.GetDirectoryName(prjFile);
            if (string.IsNullOrWhiteSpace(prjFolder)) {
                _consoleUtils?.Warning(
                        "Unable to determinate project directory",
                        new Dictionary<string, object?> {
                            { nameof(prjFile), prjFile }
                        }
                    );
                continue;
            }

            //Gathering dll file for project.
            string prjFileName = _fileSys.Path.GetFileNameWithoutExtension(prjFile);
            string prjDllFileName = $"{prjFileName}.dll";
            IDirectoryInfo prjFolderInfo = _fileSys.DirectoryInfo.New(prjFolder);
            SystemCommandOutput buildAsPluginOutput = _dotnetCommandUtils.Build(
                    prjFolder,
                    [
                            "EnableDynamicLoading=true",
                        ]
                );
            if (buildAsPluginOutput.ExitCode != 0)
                throw new SystemError($"{buildAsPluginOutput.Error}:{buildAsPluginOutput.Output}");

            IFileInfo? prjDllFile = prjFolderInfo.GetFiles(prjDllFileName, SearchOption.AllDirectories)
                .OrderByDescending(file => file.LastWriteTimeUtc)
                .FirstOrDefault(
                    file => !file.FullName.Contains("ref") && !file.FullName.Contains("refint")
                );

            if (prjDllFile == null) {
                _consoleUtils?.Warning(
                       "Unable to gather project dll file",
                       new Dictionary<string, object?> {
                            { nameof(prjFile), prjFile },
                            { nameof(prjFolder), prjFolder },
                            { nameof(prjDllFileName), prjDllFileName }
                       }
                   );
                continue;
            }

            Type[] dbTypes = _pluginUtils.GetTypes(
                    prjDllFile.FullName,
                    type => {
                        Type runtimeDbInterface = typeof(IDatabase);
                        Type[] typeInterfaces = type.GetInterfaces();
                        Type? dbInterfaceType = typeInterfaces.FirstOrDefault(
                                typeInterface => typeInterface.FullName == runtimeDbInterface.FullName && typeInterface.Assembly.GetName().Name == runtimeDbInterface.Assembly.GetName().Name
                            );

                        return dbInterfaceType != null;
                    }
                );
            workspaceDbPrjs.AddRange(
                    dbTypes.Select(
                            dbType => new DatabaseProjectMetadata {
                                Name = prjFileName,
                                Location = prjFolder,
                                DatabaseContext = dbType,
                            }
                        )
                );
        }

        return [.. workspaceDbPrjs];
    }

    /// <inheritdoc/>
    public string? GetSolutionDirectory(string workingDir) {
        IDirectoryInfo? current = _fileSys.DirectoryInfo.New(workingDir);
        string? solutionDirTmp = null;
        while (solutionDirTmp == null && current != null) {
            bool hasSolution = current.GetFiles().Any(f => f.Extension is ".sln" or ".slnx");

            if (hasSolution) {
                solutionDirTmp = current.FullName;
            }

            current = current.Parent;
        }

        return solutionDirTmp;
    }

    /// <summary>
    ///     Gets the given <paramref name="workspaceDir"/> framework mode.
    /// </summary>
    /// <param name="workspaceDir">
    ///     Workspace directory context.
    /// </param>
    /// <param name="metadataFilePath">
    ///     Workspace metadata file path that determinates its mode.
    /// </param>
    /// <param name="workspaceFolder">
    ///     Workspace directory.
    /// </param>
    /// <returns>
    ///     Workspace framework mode.
    /// </returns>
    /// <exception cref="SystemError">
    ///     - When workspace was unable to be resolved.
    /// </exception>
    DotnetWorkspaceMode GetMode(string workspaceDir, out string metadataFilePath, out string workspaceFolder) {
        if (!Path.IsPathFullyQualified(workspaceDir)) {
            string asmRunProxy = Environment.CurrentDirectory;
            if (asmRunProxy.Contains("bin"))
                asmRunProxy = asmRunProxy.Split("bin")[0];

            workspaceDir = Path.GetFullPath(workspaceDir, asmRunProxy);
        }
        workspaceFolder = workspaceDir;

        string[] workspaceFiles = _fileSys.Directory.GetFiles(workspaceDir, "*", SearchOption.TopDirectoryOnly);

        string? slnFilePath = workspaceFiles.FirstOrDefault(file => file.Contains(".sln") || file.Contains(".slnx"));
        if (!string.IsNullOrWhiteSpace(slnFilePath)) {
            metadataFilePath = slnFilePath;
            return DotnetWorkspaceMode.SOLUTION;
        }

        string? prjFilePath = workspaceFiles.FirstOrDefault(file => file.Contains(".csproj"));
        if (!string.IsNullOrWhiteSpace(prjFilePath)) {
            metadataFilePath = prjFilePath;
            return DotnetWorkspaceMode.PROJECT;
        }

        throw new SystemError("Workspace does not contain any project nor solution file");
    }
}
