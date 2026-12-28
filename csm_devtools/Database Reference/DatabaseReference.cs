using CSharp_Database_Extension;
using CSharp_Database_Extension.Common.Models;

namespace Database_Reference;

public class DatabaseReference : DatabaseBase<DatabaseReference> {

    public DatabaseReference(
            DatabaseOptions<DatabaseReference> databaseOptions,
            DatabaseDeps dbDependencies
        )
        : base(databaseOptions, dbDependencies) {
    }
}
