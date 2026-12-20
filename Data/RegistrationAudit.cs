using System.Security.Claims;
using CampRegistration.Models;
using Microsoft.EntityFrameworkCore;

namespace CampRegistration.Data;

public static class RegistrationAudit
{
    public const string Registered = "Registered";
    public const string ReRegistered = "ReRegistered";
    public const string ContactUpdated = "ContactUpdated";
    public const string MemberCancelled = "MemberCancelled";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";
    public const string SessionCancelled = "SessionCancelled";
    public const string LegacySnapshot = "LegacySnapshot";

    public sealed record Contact(string Name, string Phone, string Email);
    public static Contact CaptureContact(Registration record) =>
        new(record.ContactName, record.ContactPhone, record.ContactEmail);

    public static void Add(CampDbContext db, Registration record, string eventType,
        ClaimsPrincipal? actor, string? previousStatus = null, Contact? before = null)
    {
        var actorId = int.TryParse(actor?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? (int?)id : null;
        var entry = new RegistrationEvent
        {
            RegistrationId = record.RegistrationId,
            ActorUserId = actorId,
            ActorName = actor?.Identity?.Name ?? "系統",
            ActorRole = actor?.FindFirstValue(ClaimTypes.Role) ?? "System",
            EventType = eventType,
            OccurredAtUtc = DateTimeOffset.UtcNow,
            PreviousStatus = previousStatus,
            NewStatus = eventType == SessionCancelled ? SessionCancelled : record.Status,
            BeforeContactName = before?.Name,
            BeforeContactPhone = before?.Phone,
            BeforeContactEmail = before?.Email,
            ContactName = record.ContactName,
            ContactPhone = record.ContactPhone,
            ContactEmail = record.ContactEmail,
            CampName = record.Session.Camp.Name,
            CampLocation = record.Session.Camp.Location,
            ActivityDate = record.Session.ActivityDate,
            Note = eventType == LegacySnapshot
                ? "啟用歷程功能前的既有資料快照；原取消、審核與修改的時間及操作者未留存。" + (record.Session.IsCancelled ? "建立快照時，場次已取消。" : "")
                : null
        };
        // New registrations and their first event are inserted in the same SaveChanges.
        // Existing, detached records used during backfill are referenced only by their key.
        if (db.Entry(record).State == EntityState.Added) entry.Registration = record;
        db.RegistrationEvents.Add(entry);
    }
}
