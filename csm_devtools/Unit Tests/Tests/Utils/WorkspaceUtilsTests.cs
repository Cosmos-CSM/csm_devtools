using System.IO.Abstractions.TestingHelpers;

using CSharp_Database_Extension.Abstractions.Interfaces;

using CSM_DevTools.Common.Models;
using CSM_DevTools.Common.Utils;
using CSM_DevTools.Common.Utils.Abstractions;

using Moq;

namespace Unit_Tests.Tests.Utils;

/// <summary>
///     Tests class for <see cref="WorkspaceUtils"/>
/// </summary>
public class WorkspaceUtilsTests {

    static readonly MockFileSystem fileSysMock = new();

    static readonly Mock<IPluginUtils> pluginUtilsMock = new();

    static readonly Mock<IDotnetCommandUtils> dotnetCommandUtilsMock = new();

    /// <summary>
    ///     Command instance.
    /// </summary>
    readonly WorkspaceUtils workspaceUtils = new(fileSysMock, pluginUtilsMock.Object, dotnetCommandUtilsMock.Object);

    /// <summary>
    ///     Creates a solution into file system mock.
    /// </summary>
    /// <param name="slnName">
    ///     Solution name.
    /// </param>
    /// <param name="extension">
    ///     Solution extension.
    /// </param>
    /// <returns>
    ///     Solution directory path.
    /// </returns>
    static string ArrangeSolution(string slnName = "TestSolution", string extension = "slnx") {
        string slnDir = fileSysMock.Path.Combine(
            fileSysMock.Path.Combine(
                fileSysMock.Path.GetPathRoot(
                Environment.CurrentDirectory
                )!,
                "Solutions",
                slnName
            )
        );

        // Arranging solution directory 
        fileSysMock.AddDirectory(slnDir);
        fileSysMock.AddFile(
                fileSysMock.Path.Combine(
                        slnDir,
                        $"{slnName}.{extension}"
                    ),
                new MockFileData("solution")
            );

        return slnDir;
    }

    /// <summary>
    ///     Creates a project into file system mock.
    /// </summary>
    /// <param name="workspace">
    ///     Workspace where project is created.
    /// </param>
    /// <param name="dllPath">
    ///     Generated dll path
    /// </param>
    /// <param name="prjName">
    ///     Project name.
    /// </param>
    /// <param name="includeDll">
    ///     Whether mocking should include the dll file.
    /// </param>
    /// <returns>
    ///     Project directory path.
    /// </returns>
    static string ArrangeProject(string workspace, out string dllPath, string prjName = "TestProject", bool includeDll = false) {
        dllPath = string.Empty;
        string prjPath = fileSysMock.Path.Combine(
                workspace,
                prjName
            );

        fileSysMock.AddDirectory(prjPath);
        fileSysMock.AddFile(
                fileSysMock.Path.Combine(
                        prjPath,
                        $"{prjName}.csproj"
                    ),
                new MockFileData(prjName)
            );

        if (includeDll) {
            string prjDllPath = fileSysMock.Path.Combine(
                    prjPath,
                    "bin",
                    "debug",
                    "dotnetx.x"
                );
            fileSysMock.AddDirectory(prjDllPath);
            string dllFilePath = fileSysMock.Path.Combine(
                    prjDllPath,
                    $"{prjName}.dll"
                );
            fileSysMock.AddFile(dllFilePath, new MockFileData(prjName));

            dllPath = dllFilePath;
        }
        return prjPath;
    }

    /// <summary>
    ///     Tests method <see cref="WorkspaceUtils.GetSolutionDirectory(string)"/>, gets the workspace´s solution directory.
    /// </summary>
    /// <expecs>
    ///     - Correctly gets the solution directory from a project workspace.
    /// </expecs>
    [Fact]
    public void GetSolutionDirectory_TracksCorrectlyDirectory_FromProjectWorkspace() {
        //Arrange
        string exSlnDir = ArrangeSolution();
        string prjDir = fileSysMock.Path.Combine(
            exSlnDir,
            "TestProject"
        );
        fileSysMock.AddDirectory(prjDir);

        //Act
        string? slnDir = workspaceUtils.GetSolutionDirectory(prjDir);

        //Assert
        Assert.False(
                string.IsNullOrWhiteSpace(slnDir),
                $"Solution directory found shouldn't be null nor empty"
            );
        Assert.Equal(exSlnDir, slnDir);
    }

    /// <summary>
    ///     Tests method <see cref="WorkspaceUtils.GetSolutionDirectory(string)"/>, gets the workspace´s solution directory
    /// </summary>
    /// <expecs>
    ///     - Correctly gets the solution directory from a solution workspace.
    /// </expecs>
    [Fact]
    public void GetSolutionDirectory_TracksCorrectlyDirectory_FromSolutionWorkspace() {
        //Arrange
        string exSlnDir = ArrangeSolution();
        string prjDir = fileSysMock.Path.Combine(
            exSlnDir,
            "TestProject"
        );
        fileSysMock.AddDirectory(prjDir);

        //Act
        string? slnDir = workspaceUtils.GetSolutionDirectory(exSlnDir);

        //Assert
        Assert.False(
                string.IsNullOrWhiteSpace(slnDir),
                $"Solution directory found shouldn't be null nor empty"
            );
        Assert.Equal(exSlnDir, slnDir);
    }

    /// <summary>
    ///     Tests method <see cref="WorkspaceUtils.GetDatabaseProjects(string)"/>, gets the workspace projects with database models.
    ///     
    ///     Special Behavior: Found that some logic was wiping out the database projects metadata when the next solution project doesn´t contain any valid database type. This only happen on Solution workspaces since
    ///     project workspaces directly gets only one project context.
    /// </summary>
    /// <expecs>
    ///     - Correctly gets the workspace database projects with all aggregation, avoiding wiping out on last project no database type found.
    /// </expecs>
    [Fact]
    public void GetWorkspaceDatabaseProjects_CorrectlyGetsDatabases_AvoidsAggregationWipeOut() {
        //Arrange
        Type exDbType = typeof(IDatabase);
        string slnDir = ArrangeSolution();
        string prjDir = ArrangeProject(slnDir, out string prjDllPath, "prj1", true);
        string prjDir2 = ArrangeProject(slnDir, out string prj2DllPath, "prj2", true);
        string prjDir3 = ArrangeProject(slnDir, out string prj3DllPath, "prj3", true);

        pluginUtilsMock.Setup(
                obj => obj.GetTypes(
                        It.IsAny<string>(),
                        It.IsAny<Func<Type, bool>?>()
                    )
            )
            .Returns(
                (string dllPath, Func<Type, bool>? predicate) => {
                    if (dllPath == prjDllPath || dllPath == prj2DllPath) // Only returning valid types on project 1 or project 2 mocks.
                        return [exDbType];


                    return [];
                }
            );

        //Act
        DatabaseProjectMetadata[] dbPrjs = workspaceUtils.GetDatabaseProjects(slnDir);

        //Assert -> Here we only care about the results aggregation quantity not the content, that is covered by other unit tests.
        Assert.Equal(2, dbPrjs.Length);
        pluginUtilsMock.Verify(
                obj => obj.GetTypes(
                        It.IsAny<string>(),
                        It.IsAny<Func<Type, bool>?>()
                    ),
                Times.AtLeast(3)
            );
    }

    /// <summary>
    ///     Tests method <see cref="WorkspaceUtils.GetDatabaseProjects(string)"/>, gets the workspace projects with database models.
    /// </summary>
    /// <expecs>
    ///     - Correctly gets the projects with database models from projct workspace.
    /// </expecs>
    [Fact]
    public void GetWorkspaceDatabaseProjects_CorrectlyGetsDatabases_FromProjectWorkspace() {
        //Arrange
        Type exDbType = typeof(IDatabase);
        string slnDir = ArrangeSolution();
        string prjDir = ArrangeProject(slnDir, out string dllPath, includeDll: true);
        pluginUtilsMock.Setup(
                obj => obj.GetTypes(
                        It.Is<string>(
                                param => dllPath == param
                            ),
                        It.IsAny<Func<Type, bool>?>()
                    )
            )
            .Returns([exDbType]);

        //Act
        DatabaseProjectMetadata[] dbPrjs = workspaceUtils.GetDatabaseProjects(prjDir);

        //Assert
        DatabaseProjectMetadata dbPrj = Assert.Single(dbPrjs);

        Assert.Null(dbPrj.Assembly);
        Assert.Equal(prjDir, dbPrj.Location);
        Assert.Equal(exDbType, dbPrj.DatabaseContext);
        pluginUtilsMock.Verify(
                obj => obj.GetTypes(
                        It.Is<string>(
                                param => dllPath == param
                            ),
                        It.IsAny<Func<Type, bool>?>()
                    ),
                Times.AtLeastOnce
            );
    }

    /// <summary>
    ///     Tests method <see cref="WorkspaceUtils.GetDatabaseProjects(string)"/>, gets the workspace projects with database models.
    /// </summary>
    /// <expecs>
    ///     - Correctly gets the projects with database models from solution workspace.
    /// </expecs>
    [Fact]
    public void GetWorkspaceDatabaseProjects_CorrectlyGetsDatabases_FromSolutionWorkspace() {
        //Arrange
        Type exDbType = typeof(IDatabase);
        string slnDir = ArrangeSolution();
        string prjDir = ArrangeProject(slnDir, out string dllPath, includeDll: true);
        pluginUtilsMock.Setup(
                obj => obj.GetTypes(
                        It.Is<string>(
                                param => dllPath == param
                            ),
                        It.IsAny<Func<Type, bool>?>()
                    )
            )
            .Returns([exDbType]);

        //Act
        DatabaseProjectMetadata[] dbPrjs = workspaceUtils.GetDatabaseProjects(slnDir);

        //Assert
        DatabaseProjectMetadata dbPrj = Assert.Single(dbPrjs);

        Assert.Null(dbPrj.Assembly);
        Assert.Equal(prjDir, dbPrj.Location);
        Assert.Equal(exDbType, dbPrj.DatabaseContext);
        pluginUtilsMock.Verify(
                obj => obj.GetTypes(
                        It.Is<string>(
                                param => dllPath == param
                            ),
                        It.IsAny<Func<Type, bool>?>()
                    ),
                Times.AtLeastOnce
            );
    }
}
