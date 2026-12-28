using CSharp_Database_Extension.Abstractions.Bases;
using CSharp_Database_Extension.Common.Enums;
using CSharp_Database_Extension.Common.Models;
using CSharp_Database_Extension.Common.Utils;

using CSharp_Extension.Common.Utils;
using CSharp_Extension.Common.Utils.Abstractions.Interfaces;

namespace Database_Reference_Alternative.PostgresSQL;

/// Auto-Generated file by CSM DevKit auto migrations generation per provider (12/28/2026 2:19:30 PM)[UTC]. 
///
///
/// Design time dependencies usage can be replaced but everytime a new migration is called they will be overwritten, since
/// for design time dependencies are only needed for dependencies requirements and not actual runtime calculations.

public sealed class Database_Reference_Alternative_PostgresSQL_Designer
    : DatabaseDesignerBase<DatabaseReferenceAlternative> {

    public Database_Reference_Alternative_PostgresSQL_Designer() 
        : base(
            new ConsoleUtils()
        ) {
    }

    override public DatabaseReferenceAlternative CreateDatabase(string[] args) {
        /// Please replace signature after migration file is generated.
        DatabaseOptions<DatabaseReferenceAlternative> options = new() {
            Provider = DatabaseProviders.PostgresSQL,
            Migrations = GetType().Assembly,
            Signature = "_",
            ConnectionOptions = new DatabaseConnection {
                Host = "",
                Name = "",
                User = "_",
                Password = "_",
            }
        };

        ISystemUtils systemUtils = new SystemUtils();
        return new DatabaseReferenceAlternative(
                options,
                new DatabaseDeps {
                    SystemUtils = systemUtils,
                    ConsoleUtils = _consoleUtils,
                    DatabaseUtils = new DatabaseUtils(systemUtils),
                }
            );
    }
}