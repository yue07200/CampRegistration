using System.Reflection;
using Microsoft.EntityFrameworkCore;

namespace CampRegistration.Data;

public static class RegistrationHistorySchema
{
    public static async Task EnsureAsync(CampDbContext db)
    {
        var previousTimeout = db.Database.GetCommandTimeout();
        db.Database.SetCommandTimeout(90);
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync();
            if (db.Database.IsSqlServer())
            {
                using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("CampRegistration.HistoryUpgrade.sql")
                    ?? throw new InvalidOperationException("缺少報名歷程資料庫升級指令。");
                using var reader = new StreamReader(stream);
                await db.Database.ExecuteSqlRawAsync(await reader.ReadToEndAsync());
            }
            else if (db.Database.IsSqlite())
            {
                await db.Database.ExecuteSqlRawAsync("""
                    CREATE TABLE IF NOT EXISTS RegistrationEvents (
                        EventId INTEGER NOT NULL CONSTRAINT PK_RegistrationEvents PRIMARY KEY AUTOINCREMENT,
                        RegistrationId INTEGER NOT NULL, ActorUserId INTEGER NULL,
                        ActorName TEXT NOT NULL, ActorRole TEXT NOT NULL, EventType TEXT NOT NULL,
                        OccurredAtUtc TEXT NOT NULL, PreviousStatus TEXT NULL, NewStatus TEXT NOT NULL,
                        BeforeContactName TEXT NULL, BeforeContactPhone TEXT NULL, BeforeContactEmail TEXT NULL,
                        ContactName TEXT NOT NULL, ContactPhone TEXT NOT NULL, ContactEmail TEXT NOT NULL,
                        CampName TEXT NOT NULL, CampLocation TEXT NOT NULL, ActivityDate TEXT NOT NULL, Note TEXT NULL,
                        FOREIGN KEY (RegistrationId) REFERENCES Registrations (RegistrationId) ON DELETE RESTRICT,
                        FOREIGN KEY (ActorUserId) REFERENCES Users (UserId) ON DELETE RESTRICT
                    );
                    CREATE INDEX IF NOT EXISTS IX_RegistrationEvents_ActorUserId ON RegistrationEvents (ActorUserId);
                    CREATE INDEX IF NOT EXISTS IX_RegistrationEvents_RegistrationId_EventId ON RegistrationEvents (RegistrationId, EventId);
                    CREATE UNIQUE INDEX IF NOT EXISTS UX_RegistrationEvents_LegacySnapshot ON RegistrationEvents (RegistrationId)
                        WHERE EventType = 'LegacySnapshot';
                    """);
            }
            else throw new NotSupportedException("目前資料庫不支援報名歷程初始化。");

            while (true)
            {
                var records = await db.Registrations.AsNoTracking()
                    .Where(r => !db.RegistrationEvents.Any(e => e.RegistrationId == r.RegistrationId))
                    .Include(r => r.Session).ThenInclude(s => s.Camp)
                    .OrderBy(r => r.RegistrationId).Take(256).ToListAsync();
                if (records.Count == 0) break;
                foreach (var record in records)
                    RegistrationAudit.Add(db, record, RegistrationAudit.LegacySnapshot, null);
                await db.SaveChangesAsync();
                db.ChangeTracker.Clear();
            }
            await transaction.CommitAsync();
        }
        finally { db.Database.SetCommandTimeout(previousTimeout); }
    }
}
