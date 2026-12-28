using System.CommandLine;
using System.IO.Abstractions;

using CSharp_Database_Extension.Common.Enums;

using CSharp_Extension.Common.Extensions;
using CSharp_Extension.Common.Utils.Abstractions.Interfaces;
using CSharp_Extension.Errors;

using CSM_DevTools.Commands.Abstractions.Bases;
using CSM_DevTools.Common.Models;
using CSM_DevTools.Common.Spectre.Columns;
using CSM_DevTools.Common.Utils.Abstractions;
using CSM_DevTools.Options;

using Spectre.Console;

using CSharpMigrationFT = CSM_DevTools.Common.Constants.FileTemplates.CSharpMigrationDesigner;

namespace CSM_DevTools.Commands;

/// <summary>
///     A command that generates EntityFramework migration scripts for the database model.
/// </summary>
public class MigrateDatabaseCommand : CommandBase {

    /// <summary>
    ///     Command parameter access for Database Providers.
    /// </summary>
    public static readonly DatabaseProvidersOption DatabaseProvidersOption = new();

    /// <summary>
    ///     Command parameter access for Comment.
    /// </summary>
    public static readonly CommentOption CommentOption = new();

    /// <summary>
    ///     File system access.
    /// </summary>
    readonly IFileSystem _fileSystem;

    /// <summary>
    ///     Console utilities.
    /// </summary>
    readonly IConsoleUtils? _consoleUtils;

    /// <summary>
    ///     Workspace utilities.
    /// </summary>
    readonly IWorkspaceUtils _workspaceUtils;

    /// <summary>
    ///     Dependency that handles [.Net] command invokations.
    /// </summary>
    readonly IDotnetCommandUtils _dotnetCmdUtils;

    /// <summary>
    ///     Dependency that handles file templates access.
    /// </summary>
    readonly IFileTemplatesUtils _fileTemplateUtils;

    /// <summary>
    ///     Creates a new instancee.
    /// </summary>
    /// <param name="fileSystem">
    ///     File system access.
    /// </param>
    /// <param name="workspaceUtils">
    ///     Workspace utilities.
    /// </param>
    /// <param name="consoleUtils">
    ///     Console utilities.
    /// </param>
    /// <param name="dotnetCmdUtils">
    ///     Dotnet commands utilities.
    /// </param>
    /// <param name="fileTemplateUtils">
    ///     File template utilities.
    /// </param>
    public MigrateDatabaseCommand(
        IFileSystem fileSystem,
        IWorkspaceUtils workspaceUtils,
        IDotnetCommandUtils dotnetCmdUtils,
        IFileTemplatesUtils fileTemplateUtils,

        IConsoleUtils? consoleUtils = null
    )
    : base(
        "migrate",
        "Generates EntityFramework migration scripts",
        [
                CommentOption,
                DatabaseProvidersOption,
            ]
    ) {
        _fileSystem = fileSystem;
        _consoleUtils = consoleUtils;
        _workspaceUtils = workspaceUtils;
        _dotnetCmdUtils = dotnetCmdUtils;
        _fileTemplateUtils = fileTemplateUtils;

        SetAction(OnAction);
    }

    /// <summary>
    ///     Action executed on command requested.
    ///     
    ///     <list type="number">
    ///         <item>
    ///             Determinates the solution to migrate working directory. 
    ///         </item>    
    ///         <item>
    ///             Determinates the available database projects to generate database-provider scoped migrations. 
    ///         </item>
    ///         <item>
    ///             Generates migrations assemblies for selected/determinated database projects
    ///         </item>
    ///     </list>
    /// </summary>  
    /// <param name="parseResult"></param>
    public async Task OnAction(ParseResult parseResult) {
        Status statusView = AnsiConsole.Status().Spinner(Spinner.Known.Aesthetic).SpinnerStyle(Style.Parse("cyan3"));

        // Remember the format for this property is the context class name: ex. SecurityDatabase, SystemDatabase
        string? preDatabase = parseResult.GetValue(DatabaseCommand.DatabaseOption);

        // Whether on single project found auto select it.
        bool autoSelect = parseResult.GetValue(DatabaseCommand.AutoSelectOption) ?? false;

        // Whether the command should auto select all available options for migration.
        bool selectAll = parseResult.GetValue(DatabaseCommand.SelectAllOption) ?? false;

        // Pre defined working directory to apply command.
        string workingDir = parseResult.GetValue(DatabaseCommand.WorkingDirectoryOption)
            ?? Environment.CurrentDirectory;


        // First we track available solution databases to create migrations.
        DatabaseProjectMetadata[] dbPrjs = [];
        statusView.Start(
                "Getting solution database projects",
                statusCtx => {
                    dbPrjs = _workspaceUtils.GetDatabaseProjects(workingDir);
                }
            );

        if (dbPrjs == null || dbPrjs.Length == 0)
            throw new SystemError(
                    "No database models found to migrate",
                    data: new Dictionary<string, object?> {
                        { nameof(workingDir), workingDir },
                    }
                );

        // Determinating databases to migrate.
        DatabaseProjectMetadata[] toMigrateDbPrjs = [];
        if (selectAll) {
            toMigrateDbPrjs = [.. dbPrjs];
        } else if (dbPrjs.Length == 1 && autoSelect) {
            toMigrateDbPrjs = [.. dbPrjs];
        } else if (preDatabase != null) {
            DatabaseProjectMetadata? preDbPrj = dbPrjs.FirstOrDefault(
                    dbPrj => dbPrj.DatabaseContext.Name == preDatabase
                );

            if (preDbPrj is null)
                throw new SystemError(
                    "Unknown defined database",
                    data: new Dictionary<string, object?> {
                        { nameof(workingDir), workingDir },
                        { nameof(dbPrjs), string.Join(", ", dbPrjs.Select(dbPrj => dbPrj.DatabaseContext.Name)) }
                    }
                );

            toMigrateDbPrjs = [(DatabaseProjectMetadata)preDbPrj];
        } else {
            // If no automatic database designation triggers, we display a multi selection prompt.

            MultiSelectionPrompt<DatabaseProjectMetadata> prompt = new() {
                Title = "[teal]Select database models to migrate[/]:",
                Converter = choice => choice.Name,
                Required = true,
                PageSize = 20
            };
            prompt.AddChoices(dbPrjs);

            toMigrateDbPrjs = [.. AnsiConsole.Prompt(prompt)];
        }

        // Determinating providers for migrations
        DatabaseProviders[] dbProviders = parseResult.GetValue(DatabaseProvidersOption) ?? [];
        if (dbProviders.Length == 0) {
            DatabaseProviders[] availableProviders = Enum.GetValues<DatabaseProviders>();

            if (selectAll) {
                dbProviders = availableProviders;
            } else {
                MultiSelectionPrompt<DatabaseProviders> providerSelectionPrompt = new() {
                    Title = "Select database providers for migrations",
                    Required = true,
                    PageSize = 10,
                };
                providerSelectionPrompt.AddChoices(availableProviders);

                dbProviders = [.. AnsiConsole.Prompt(providerSelectionPrompt)];
            }
        }

        // Finally with the context of what databases to migrate, we migrate them.
        string comment = parseResult.GetValue(CommentOption) ?? Guid.NewGuid().ToString();
        string slnDir = _workspaceUtils.GetSolutionDirectory(workingDir)
            ?? throw new SystemError(
                    "No solution directory found from workspace",
                    data: new Dictionary<string, object?> {
                        { nameof(workingDir), workingDir },
                    }
                );

        // Now we create asynchronous migration tasks to parallelize.
        IEnumerable<(DatabaseProjectMetadata project, DatabaseProviders provider)> migrations = toMigrateDbPrjs
            .SelectMany(
                project => dbProviders,
                (project, provider) => (project, provider)
            );

        await AnsiConsole.Progress()
            .Columns(
                new SpinnerColumn {
                    Spinner = Spinner.Known.Arc
                },
                new TaskDescriptionColumn {
                    Alignment = Justify.Left,
                },
                new CustomElapsedTimeColumn()
            )
            .StartAsync(
                async ctx => {
                    await Parallel.ForEachAsync(
                          migrations,
                          async (migration, cancellationToken) => {
                              string taskTitle = $"[darkorange]{migration.project.Name}[/] [cyan3]({migration.provider})[/]";
                              ProgressTask task = ctx.AddTask(taskTitle).IsIndeterminate();

                              await MigrateDatabase(migration.project, migration.provider, slnDir, comment, task, taskTitle, cancellationToken);

                              task.StopTask();
                          }
                      );
                }
            );
    }

    /// <summary>
    ///     Migrates a database from given context as a parallel task.
    /// </summary>
    /// <param name="dbPrj">
    ///     Database project metadata.
    /// </param>
    /// <param name="dbProvider">
    ///     Database migration provider.
    /// </param>
    /// <param name="slnDir">
    ///     Solution workspace directory.
    /// </param>
    /// <param name="comment">
    ///     Migration comment identifier.
    /// </param>
    /// <param name="taskCtx">
    ///     Progress task context.
    /// </param>
    /// <param name="taskTitle">
    ///     Progress task aggregated title.
    /// </param>
    /// <param name="cancellationToken">
    ///     Asynchronous cancellation token.
    /// </param>
    /// <returns>
    ///     Parallelized task operation.
    /// </returns>
    /// <exception cref="SystemError">
    ///     - When create project command returns invalid exit code.
    ///     - When logic was unable to locate a valid migration project file.
    /// </exception>
    async Task MigrateDatabase(
            DatabaseProjectMetadata dbPrj,
            DatabaseProviders dbProvider,
            string slnDir, string comment,
            ProgressTask taskCtx,
            string taskTitle,
            CancellationToken cancellationToken
        ) {

        string dbMigrationPrjName = $"{dbPrj.Name}.{dbProvider}";
        string dbMigrationPrjFileName = $"{dbMigrationPrjName}.csproj";
        IDirectoryInfo slnDirInfo = _fileSystem.DirectoryInfo.New(slnDir);

        IFileInfo? dbMigrationPrjFile = slnDirInfo.GetFiles(dbMigrationPrjFileName, SearchOption.AllDirectories).FirstOrDefault();

        // Provider migrations project doesn´t exist, we create one.
        if (dbMigrationPrjFile == null) {
            taskCtx.Description($"{taskTitle} - Creating migration project");

            SystemCommandOutput createMigrationPrjOutput = await _dotnetCmdUtils.CreateProject(dbMigrationPrjName, slnDir, cancellationToken: cancellationToken);
            if (createMigrationPrjOutput.ExitCode != 0)
                throw new SystemError($"{createMigrationPrjOutput.Error}:{createMigrationPrjOutput.Output}");

            dbMigrationPrjFile = slnDirInfo.GetFiles(dbMigrationPrjFileName, SearchOption.AllDirectories).FirstOrDefault();
        }

        if (dbMigrationPrjFile == null)
            throw new SystemError(
                    "Migrations project not found",
                    data: new Dictionary<string, object?> {
                        { nameof(slnDir), slnDir },
                        { nameof(dbMigrationPrjFileName), dbMigrationPrjFileName },
                    }
                );

        taskCtx.Description($"{taskTitle} - Referencing database model project");
        SystemCommandOutput databaseReferenceOutput = _dotnetCmdUtils.Reference(dbMigrationPrjName, dbPrj.Name, slnDir);
        if (databaseReferenceOutput.ExitCode != 0)
            throw new SystemError($"{databaseReferenceOutput.Error}:{databaseReferenceOutput.Output}");


        taskCtx.Description($"{taskTitle} - Referencing EntityFramework Design package");
        SystemCommandOutput efDesignRefOutput = _dotnetCmdUtils.Reference(
                dbMigrationPrjName,
                "Microsoft.EntityFrameworkCore.Design",
                slnDir,
                referenceType: "package"
            );
        if (efDesignRefOutput.ExitCode != 0)
            throw new SystemError($"{efDesignRefOutput.Error}:{efDesignRefOutput.Output}");

        string providerPackage = dbProvider switch {
            DatabaseProviders.PostgresSQL => "Npgsql.EntityFrameworkCore.PostgreSQL",
            DatabaseProviders.SQLServer => "Microsoft.EntityFrameworkCore.SqlServer",

            _ => throw new SystemError($"Unsupported database provider ({dbProvider})")
        };

        taskCtx.Description($"{taskTitle} - Referencing EntityFramework provider translator package");
        SystemCommandOutput efProviderRefOutput = _dotnetCmdUtils.Reference(
                dbMigrationPrjName,
                providerPackage,
                slnDir,
                referenceType: "package"
            );
        if (efProviderRefOutput.ExitCode != 0)
            throw new SystemError($"{efProviderRefOutput.Error}:{efProviderRefOutput.Output}");

        taskCtx.Description($"{taskTitle} - Referencing CSharp Extension Database package");
        SystemCommandOutput extDbRefOutput = _dotnetCmdUtils.Reference(
                dbMigrationPrjName,
                "CSharp.Database.Extension",
                slnDir,
                referenceType: "package"
            );
        if (extDbRefOutput.ExitCode != 0)
            throw new SystemError($"{extDbRefOutput.Error}:{extDbRefOutput.Output}");

        string dbMigrationPrjPath = dbMigrationPrjFile.Directory!.FullName;
        string templateClassFile = Path.Combine(dbMigrationPrjPath, "Class1.cs");
        if (File.Exists(templateClassFile)) {
            File.Delete(templateClassFile);
        }

        taskCtx.Description($"{taskTitle} - Writing database designer class");

        string dbMigrationNamespace = dbMigrationPrjName.Replace(' ', '_');
        string designerFileName = $"{dbMigrationPrjName.Replace(' ', '.')}.Designer";
        string designerFilePath = Path.Combine(dbMigrationPrjPath, $"{designerFileName}.cs");
        string providerMethod = dbProvider switch {
            DatabaseProviders.SQLServer => "UseSqlServer",
            DatabaseProviders.PostgresSQL => "UseNpgsql",
            _ => throw new SystemError(
                    $"Unsupported database provider",
                    data: new Dictionary<string, object?> {
                        { "Provider", dbProvider }
                    }
                ),
        };

        Dictionary<string, string> replacements = new() {
                { CSharpMigrationFT.NamespaceToken, dbMigrationNamespace },
                { CSharpMigrationFT.DateToken, DateTime.UtcNow.ToString() },
                { CSharpMigrationFT.DatabaseContextToken, dbPrj.DatabaseContext.Name },
                { CSharpMigrationFT.DatabaseProviderToken, $"{nameof(DatabaseProviders)}.{dbProvider}" },
                { CSharpMigrationFT.ClassNameToken, designerFileName.Replace('.', '_') }
            };

        string fileTemplate = _fileTemplateUtils.Get(CSharpMigrationFT.FileName);
        fileTemplate = fileTemplate.ReplaceTokens(replacements);


        await File.WriteAllTextAsync(designerFilePath, fileTemplate, cancellationToken);

        taskCtx.Description($"{taskTitle} - Restoring migrations project");
        SystemCommandOutput restoreOutput = _dotnetCmdUtils.Restore(dbMigrationPrjPath);
        if (restoreOutput.ExitCode != 0)
            throw new SystemError($"{restoreOutput.Error}:{restoreOutput.Output}");

        taskCtx.Description($"{taskTitle} - Generating EntityFramework migration files");

        string prjRelativePath = Path.GetRelativePath(
                slnDir,
                dbMigrationPrjFile.FullName
            );
        SystemCommandOutput commandOutput = _dotnetCmdUtils.EntityFrameworkMigrate(slnDir, comment, prjRelativePath);
        if (commandOutput.ExitCode != 0)
            throw new SystemError($"{commandOutput.Error}:{commandOutput.Output}");

        taskCtx.Description($"{taskTitle} - Migration completed");
        taskCtx.StopTask();
    }
}
