using EfuCrm.Crm;
using EfuCrm.Erp;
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

    // ERP
    public DbSet<MoneyEntry> MoneyEntries => Set<MoneyEntry>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<TaxItem> TaxItems => Set<TaxItem>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectTask> ProjectTasks => Set<ProjectTask>();
    public DbSet<TimeEntry> TimeEntries => Set<TimeEntry>();
    public DbSet<StaffMember> StaffMembers => Set<StaffMember>();
    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();
    public DbSet<Asset> Assets => Set<Asset>();
    public DbSet<AssetHandover> AssetHandovers => Set<AssetHandover>();

    /// <summary>All CRM tables live in their own "crm" schema, apart from anything else in the database.</summary>
    public const string Schema = "crm";

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.HasDefaultSchema(Schema);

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

        ConfigureErp(b);
    }

    private static void ConfigureErp(ModelBuilder b)
    {
        b.Entity<MoneyEntry>(e =>
        {
            e.HasIndex(x => new { x.Day, x.Kind });
            e.HasIndex(x => x.InvoiceId).IsUnique().HasFilter("[InvoiceId] IS NOT NULL"); // one income line per paid invoice
        });
        b.Entity<Invoice>(e =>
        {
            e.HasIndex(x => x.Number).IsUnique();
            e.HasIndex(x => x.Status);
        });
        b.Entity<Project>().HasMany(x => x.Tasks).WithOne().HasForeignKey(t => t.ProjectId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Project>().HasMany(x => x.Hours).WithOne().HasForeignKey(t => t.ProjectId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<TimeEntry>().HasIndex(x => new { x.ProjectId, x.InvoiceId });
        b.Entity<StaffMember>().HasIndex(x => x.UserId);
        b.Entity<LeaveRequest>().HasOne(x => x.Staff).WithMany().HasForeignKey(x => x.StaffMemberId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Asset>().HasOne(x => x.Holder).WithMany().HasForeignKey(x => x.HolderStaffId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<AssetHandover>().HasIndex(x => x.AssetId);

        // Money as 18,2 and enums as readable text, like the CRM tables.
        b.Entity<MoneyEntry>(e => { e.Property(x => x.Amount).HasPrecision(18, 2); e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20); e.Property(x => x.Product).HasConversion<string>().HasMaxLength(20); });
        b.Entity<Invoice>(e => { e.Property(x => x.Amount).HasPrecision(18, 2); e.Property(x => x.Product).HasConversion<string>().HasMaxLength(20); e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20); });
        b.Entity<Project>(e =>
        {
            e.Property(x => x.Value).HasPrecision(18, 2);
            e.Property(x => x.HourlyRate).HasPrecision(18, 2);
            e.Property(x => x.Billed).HasPrecision(18, 2);
            e.Property(x => x.Service).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Stage).HasConversion<string>().HasMaxLength(20);
        });
        b.Entity<TimeEntry>().Property(x => x.Hours).HasPrecision(6, 2);
        b.Entity<StaffMember>(e =>
        {
            e.Property(x => x.MonthlyGross).HasPrecision(18, 2);
            e.Property(x => x.Branch).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Contract).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.Today).HasConversion<string>().HasMaxLength(20);
        });
        b.Entity<LeaveRequest>(e => { e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20); e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20); });
        b.Entity<Asset>(e => { e.Property(x => x.Value).HasPrecision(18, 2); e.Property(x => x.Type).HasConversion<string>().HasMaxLength(20); });
    }
}
