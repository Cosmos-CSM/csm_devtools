using CSharp_Database_Extension;
using CSharp_Database_Extension.Common.Models;

namespace Database_Reference_Alternative;

public class DatabaseReferenceAlternative
    : DatabaseBase<DatabaseReferenceAlternative> {

    public DatabaseReferenceAlternative(
             DatabaseOptions<DatabaseReferenceAlternative> dbOptions,
             DatabaseDeps dbDeps
         )
         : base(dbOptions, dbDeps) {
    }
}
