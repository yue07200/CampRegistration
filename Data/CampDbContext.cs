using CampRegistration.Models;
using Microsoft.EntityFrameworkCore;
namespace CampRegistration.Data;
public class CampDbContext(DbContextOptions<CampDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Camp> Camps => Set<Camp>();
    public DbSet<CampSession> CampSessions => Set<CampSession>();
    public DbSet<Registration> Registrations => Set<Registration>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<AppUser>().HasKey(x => x.UserId);
        b.Entity<AppUser>().HasIndex(x => x.Email).IsUnique();
        b.Entity<CampSession>().HasKey(x => x.SessionId);
        b.Entity<CampSession>().HasOne(x => x.Camp).WithMany(x => x.Sessions).HasForeignKey(x => x.CampId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Registration>().HasOne(x => x.User).WithMany(x => x.Registrations).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Registration>().HasOne(x => x.Session).WithMany(x => x.Registrations).HasForeignKey(x => x.SessionId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Registration>().HasIndex(x => new { x.UserId, x.SessionId }).IsUnique().HasDatabaseName("UX_Registrations_Active").HasFilter("[Status] IN ('Pending', 'Approved')");
        b.Entity<CampSession>().ToTable(t => {
            t.HasCheckConstraint("CK_Sessions_Capacity", "[Capacity] > 0");
            t.HasCheckConstraint("CK_Sessions_Dates", "[RegistrationStart] <= [RegistrationEnd] AND [RegistrationEnd] <= [ActivityDate]");
        });
        b.Entity<AppUser>().ToTable(t => t.HasCheckConstraint("CK_Users_Role", "[Role] IN ('Member', 'Admin')"));
        b.Entity<Registration>().ToTable(t => t.HasCheckConstraint("CK_Registrations_Status", "[Status] IN ('Pending', 'Approved', 'Rejected', 'Cancelled', 'SessionCancelled')"));
    }
}
