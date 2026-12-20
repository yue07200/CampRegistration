using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;

namespace CampRegistration.Data;

public static class DatabaseErrors
{
    public static bool IsUniqueViolation(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is SqliteException { SqliteExtendedErrorCode: 2067 or 1555 }
                or SqlException { Number: 2601 or 2627 })
                return true;
        }
        return false;
    }
}
