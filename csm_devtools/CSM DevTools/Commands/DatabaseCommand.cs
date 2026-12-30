using System.CommandLine;

using CSM_DevTools.Commands.Abstractions.Bases;
using CSM_DevTools.Options;

namespace CSM_DevTools.Commands;

/// <summary>
///     Represents commands for Database interactions.
/// </summary>
public partial class DatabaseCommand : CommandBase {

    /// <summary>
    ///     Instance to track [online] option value at this command scope. 
    /// </summary>
    public static readonly OnlineOption OnlineOption = new();

    /// <summary>
    ///     Instance to track [database] option value at this command scope.
    /// </summary>
    public static readonly DatabaseOption DatabaseOption = new();

    /// <summary>
    ///     Instance to track [autoSelect] option value at this command scope.
    /// </summary>
    public static readonly AutoSelectOption AutoSelectOption = new();

    /// <summary>
    ///     Instancee to track [selectAll] option valuee at this command scope.
    /// </summary>
    public static readonly SelectAllOption SelectAllOption = new();

    /// <summary>
    ///     Instance to track [workingDireectory] option value at this command scope.
    /// </summary>
    public static readonly WorkingDirectoryOption WorkingDirectoryOption = new();

    /// <summary>
    ///     Creates a new instancee
    /// </summary>
    /// <param name="syncCommand">
    ///     Database synchronization command.
    /// </param>
    /// <param name="migrateCommand">
    ///     Database migration command.
    /// </param>
    public DatabaseCommand(
            SyncDatabaseCommand syncCommand,
            MigrateDatabaseCommand migrateCommand
        )
        : base(
            "db",
            "Database update related commands",
            [
                    OnlineOption,
                    DatabaseOption,
                    SelectAllOption,
                    AutoSelectOption,
                    WorkingDirectoryOption,
                ],
            subCommands: [
                    syncCommand,
                    migrateCommand,
                ]
        ) {
    }

    public override Task Execute(ParseResult ctx) {
        throw new NotImplementedException();
    }
}
