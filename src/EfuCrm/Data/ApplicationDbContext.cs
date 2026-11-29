using EfuCrm.Crm;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace EfuCrm.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    // Access
    public DbSet<StaffRole> StaffRoles => Set<StaffRole>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<UserPermissionOverride> UserPermissionOverrides => Set<UserPermissionOverride>();
    public DbSet<AccessChangeLog> AccessChangeLogs => Set<AccessChangeLog>();

    // CRM
    public DbSet<Contact> Contacts => Set<Contact>();
    public DbSet<PipelineCard> PipelineCards => Set<PipelineCard>();
    public DbSet<Activity> Activities => Set<Activity>();
    public DbSet<Reminder> Reminders => Set<Reminder>();
    public DbSet<RouteNeed> RouteNeeds => Set<RouteNeed>();
    public DbSet<FunderProgram> FunderPrograms => Set<FunderProgram>();
    public DbSet<SmsCampaign> SmsCampaigns => Set<SmsCampaign>();
    public DbSet<RankVisit> RankVisits => Set<RankVisit>();

    // Apps (EfuLogistix, EfuChat)
    public DbSet<AppStat> AppStats => Set<AppStat>();
    public DbSet<AppSyncState> AppSyncStates => Set<AppSyncState>();
    public DbSet<AppPerson> AppPeople => Set<AppPerson>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<ApplicationUser>(e =>
        {
            e.Property(u => u.FullName).HasMaxLength(120);
            e.HasOne(u => u.StaffRole).WithMany(r => r.Users).HasForeignKey(u => u.StaffRoleId).OnDelete(DeleteBehavior.SetNull);
        });

        b.Entity<StaffRole>().HasIndex(r => r.Name).IsUnique();
        b.Entity<RolePermission>(e =>
        {
            e.HasIndex(p => new { p.StaffRoleId, p.FeatureKey }).IsUnique();
            e.HasOne(p => p.StaffRole).WithMany(r => r.Permissions).HasForeignKey(p => p.StaffRoleId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<UserPermissionOverride>(e =>
        {
            e.HasIndex(p => new { p.UserId, p.FeatureKey }).IsUnique();
            e.HasOne(p => p.User).WithMany(u => u.PermissionOverrides).HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Contact>(e =>
        {
            e.HasIndex(c => c.Name);
            e.HasIndex(c => c.Phone);
        });
        b.Entity<PipelineCard>(e =>
        {
            e.HasIndex(c => new { c.Pipeline, c.Stage });
            e.HasOne(c => c.Contact).WithMany(c => c.Cards).HasForeignKey(c => c.ContactId).OnDelete(DeleteBehavior.Cascade);
        });
        // One target per route and vehicle type, even when two people save at once.
        b.Entity<RouteNeed>().HasIndex(n => new { n.Route, n.VehicleType }).IsUnique();
        b.Entity<Activity>().HasOne(a => a.Contact).WithMany(c => c.Activities).HasForeignKey(a => a.ContactId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Reminder>(e =>
        {
            e.HasIndex(r => new { r.Done, r.DueAt });
            e.HasOne(r => r.Contact).WithMany(c => c.Reminders).HasForeignKey(r => r.ContactId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<AppStat>(e =>
        {
            e.HasIndex(x => new { x.App, x.Day, x.Key }).IsUnique();
            e.Property(x => x.App).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Value).HasPrecision(18, 2);
        });
        b.Entity<AppSyncState>(e =>
        {
            e.HasIndex(x => x.App).IsUnique();
            e.Property(x => x.App).HasConversion<string>().HasMaxLength(20);
        });
        b.Entity<AppPerson>(e =>
        {
            e.HasIndex(x => new { x.App, x.Phone }).IsUnique();
            e.HasIndex(x => x.Phone);
            e.Property(x => x.App).HasConversion<string>().HasMaxLength(20);
        });
        b.Entity<SmsCampaign>().Property(s => s.Channel).HasConversion<string>().HasMaxLength(20);

        // Store enums as readable text, so the database is easy to read in Azure.
        b.Entity<Contact>().Property(c => c.Type).HasConversion<string>().HasMaxLength(20);
        b.Entity<Contact>().Property(c => c.Source).HasConversion<string>().HasMaxLength(20);
        b.Entity<PipelineCard>().Property(c => c.Pipeline).HasConversion<string>().HasMaxLength(30);
        b.Entity<PipelineCard>().Property(c => c.Segment).HasConversion<string>().HasMaxLength(20);
        b.Entity<Activity>().Property(a => a.Kind).HasConversion<string>().HasMaxLength(20);
        b.Entity<FunderProgram>().Property(f => f.Status).HasConversion<string>().HasMaxLength(20);
        b.Entity<SmsCampaign>().Property(s => s.Status).HasConversion<string>().HasMaxLength(20);
        b.Entity<SmsCampaign>().Property(s => s.Audience).HasConversion<string>().HasMaxLength(20);
        b.Entity<RolePermission>().Property(p => p.Level).HasConversion<string>().HasMaxLength(10);
        b.Entity<UserPermissionOverride>().Property(p => p.Level).HasConversion<string>().HasMaxLength(10);
    }
}
