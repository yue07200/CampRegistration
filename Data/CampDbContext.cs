using CampRegistration.Models;
using Microsoft.EntityFrameworkCore;
namespace CampRegistration.Data;
public class CampDbContext(DbContextOptions<CampDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Camp> Camps => Set<Camp>();
    public DbSet<CampSession> CampSessions => Set<CampSession>();
    public DbSet<Registration> Registrations => Set<Registration>();
    public DbSet<RegistrationEvent> RegistrationEvents => Set<RegistrationEvent>();

    private void CheckHistoryIsAppendOnly()
    {
        if (ChangeTracker.Entries<RegistrationEvent>().Any(x => x.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("報名歷程僅允許新增，不可修改或刪除既有紀錄。");
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        CheckHistoryIsAppendOnly();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        CheckHistoryIsAppendOnly();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<AppUser>().HasKey(x => x.UserId);
        b.Entity<AppUser>().HasIndex(x => x.Email).IsUnique();
        b.Entity<CampSession>().HasKey(x => x.SessionId);
        b.Entity<CampSession>().HasOne(x => x.Camp).WithMany(x => x.Sessions).HasForeignKey(x => x.CampId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Registration>().HasOne(x => x.User).WithMany(x => x.Registrations).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Registration>().HasOne(x => x.Session).WithMany(x => x.Registrations).HasForeignKey(x => x.SessionId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<RegistrationEvent>().HasKey(x => x.EventId);
        b.Entity<RegistrationEvent>().HasOne(x => x.Registration).WithMany(x => x.Events).HasForeignKey(x => x.RegistrationId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<RegistrationEvent>().HasOne(x => x.ActorUser).WithMany().HasForeignKey(x => x.ActorUserId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<RegistrationEvent>().HasIndex(x => new { x.RegistrationId, x.EventId });
        b.Entity<RegistrationEvent>().HasIndex(x => x.RegistrationId).IsUnique().HasDatabaseName("UX_RegistrationEvents_LegacySnapshot").HasFilter("[EventType] = 'LegacySnapshot'");
        b.Entity<Registration>().HasIndex(x => new { x.UserId, x.SessionId }).IsUnique().HasDatabaseName("UX_Registrations_Active").HasFilter("[Status] IN ('Pending', 'Approved')");
        b.Entity<CampSession>().ToTable(t => {
            t.HasCheckConstraint("CK_Sessions_Capacity", "[Capacity] > 0");
            t.HasCheckConstraint("CK_Sessions_Dates", "[RegistrationStart] <= [RegistrationEnd] AND [RegistrationEnd] <= [ActivityDate]");
        });
        b.Entity<AppUser>().ToTable(t => t.HasCheckConstraint("CK_Users_Role", "[Role] IN ('Member', 'Admin')"));
        b.Entity<Registration>().ToTable(t => t.HasCheckConstraint("CK_Registrations_Status", "[Status] IN ('Pending', 'Approved', 'Rejected', 'Cancelled', 'SessionCancelled')"));
    }
}
