using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace CampRegistration.Data;

public static class SessionWriteLock
{
    public static async Task<IDbContextTransaction> AcquireAsync(CampDbContext db, int sessionId)
    {
        var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            // Hold the session's write lock until the check and save both finish.
            // SQL Server locks this row; SQLite serializes writers in the database.
            // The value does not change, so existing databases need no new columns.
            await db.CampSessions.Where(x => x.SessionId == sessionId)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.Capacity, x => x.Capacity));
            return transaction;
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }
}
