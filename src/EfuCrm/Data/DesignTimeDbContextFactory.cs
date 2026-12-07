using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EfuCrm.Data;

/// <summary>
/// Used only by the "dotnet ef" tools to create migrations. It never connects to a database,
/// so the connection string here is a placeholder; the real one comes from Azure settings.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true); // same as Program.cs
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql("Host=localhost;Database=efucrm;Username=postgres", pg => pg.MigrationsHistoryTable("__EFMigrationsHistory", ApplicationDbContext.Schema))
            .Options;
        return new ApplicationDbContext(options);
    }
}
