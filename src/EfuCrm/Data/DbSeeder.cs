using EfuCrm.Crm;
using EfuCrm.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EfuCrm.Data;

/// <summary>
/// Runs at start-up: applies database migrations, creates the standard roles, the first admin
/// (from configuration, never from code) and, when switched on, sample data for testing.
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<ApplicationDbContext>();
        var config = sp.GetRequiredService<IConfiguration>();
        var log = sp.GetRequiredService<ILoggerFactory>().CreateLogger("Seed");

        await db.Database.MigrateAsync();

        if (!await db.StaffRoles.AnyAsync())
        {
            db.StaffRoles.AddRange(StandardRoles());
            await db.SaveChangesAsync();
            log.LogInformation("Created standard roles");
        }

        // First admin: set Seed__AdminEmail and Seed__AdminPassword in Azure App Service settings.
        var email = config["Seed:AdminEmail"];
        var password = config["Seed:AdminPassword"];
        if (!string.IsNullOrWhiteSpace(email) && !string.IsNullOrWhiteSpace(password) && !await db.Users.AnyAsync())
        {
            var users = sp.GetRequiredService<UserManager<ApplicationUser>>();
            // The admin role may have been renamed or removed by hand; make sure one exists.
            var adminRole = await db.StaffRoles.FirstOrDefaultAsync(r => r.IsAdmin);
            if (adminRole is null)
            {
                adminRole = StandardRoles().First(r => r.IsAdmin);
                var baseName = adminRole.Name;
                for (var n = 1; await db.StaffRoles.AnyAsync(r => r.Name == adminRole.Name); n++)
                    adminRole.Name = n == 1 ? $"{baseName} (restored)" : $"{baseName} (restored {n})";
                db.StaffRoles.Add(adminRole);
                await db.SaveChangesAsync();
                log.LogWarning("No admin role found; created {Role}", adminRole.Name);
            }
            var admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = config["Seed:AdminName"] ?? "Admin",
                StaffRoleId = adminRole.Id
            };
            var result = await users.CreateAsync(admin, password);
            if (result.Succeeded) log.LogInformation("Created first admin {Email}", email);
            else log.LogError("Could not create admin: {Errors}", string.Join("; ", result.Errors.Select(e => e.Description)));
        }

        // The tax card lines on the Finance page; values are filled in with the accountant.
        if (!await db.TaxItems.AnyAsync())
        {
            db.TaxItems.AddRange(
                new Erp.TaxItem { Name = "VAT this month", Order = 1 },
                new Erp.TaxItem { Name = "PAYE (office staff)", Order = 2 },
                new Erp.TaxItem { Name = "Next filing date", Order = 3 });
            await db.SaveChangesAsync();
        }

        if (config.GetValue<bool>("Seed:SampleData") && !await db.Contacts.AnyAsync())
        {
            await AddSampleDataAsync(db);
            log.LogInformation("Added sample CRM data");
        }
    }

    private static StaffRole Role(string name, string desc, params (string Key, AccessLevel Level, bool Approve)[] perms) => new()
    {
        Name = name,
        Description = desc,
        Permissions = perms.Select(p => new RolePermission { FeatureKey = p.Key, Level = p.Level, CanApprove = p.Approve }).ToList()
    };

    public static IEnumerable<StaffRole> StandardRoles()
    {
        yield return new StaffRole { Name = "Admin", Description = "Everything", IsAdmin = true };

        yield return Role("Office manager", "Transport office, clients, leave",
            (Features.Dashboard, AccessLevel.View, false),
            (Features.Contacts, AccessLevel.Delete, false),
            (Features.Owners, AccessLevel.Delete, false),
            (Features.Drivers, AccessLevel.Delete, false),
            (Features.Clients, AccessLevel.Delete, false),
            (Features.Marketing, AccessLevel.View, false),
            (Features.StaffOwnLeave, AccessLevel.Edit, false),
            (Features.AssetsOwn, AccessLevel.View, false),
            (Features.Apps, AccessLevel.View, false),
            (Features.AppsPeople, AccessLevel.View, false));

        yield return Role("Marketing & recruiting officer", "CRM except Funders",
            (Features.Dashboard, AccessLevel.View, false),
            (Features.Contacts, AccessLevel.Edit, false),
            (Features.Owners, AccessLevel.Edit, false),
            (Features.Drivers, AccessLevel.Edit, false),
            (Features.Clients, AccessLevel.Edit, false),
            (Features.Marketing, AccessLevel.Edit, false),
            (Features.AppsPeople, AccessLevel.View, false),
            (Features.StaffOwnLeave, AccessLevel.Edit, false),
            (Features.AssetsOwn, AccessLevel.View, false));

        yield return Role("Accountant", "Finance only",
            (Features.FinanceMoney, AccessLevel.Edit, false),
            (Features.FinanceInvoices, AccessLevel.Edit, false),
            (Features.FinanceTax, AccessLevel.Edit, false),
            (Features.StaffPayroll, AccessLevel.View, false));

        yield return Role("Developer", "Projects, own hours",
            (Features.Projects, AccessLevel.Edit, false),
            (Features.StaffOwnLeave, AccessLevel.Edit, false),
            (Features.AssetsOwn, AccessLevel.View, false));

        yield return Role("Support agent", "Contacts, view only",
            (Features.Dashboard, AccessLevel.View, false),
            (Features.Contacts, AccessLevel.View, false),
            (Features.StaffOwnLeave, AccessLevel.Edit, false));
    }

    private static async Task AddSampleDataAsync(ApplicationDbContext db)
    {
        var now = DateTime.UtcNow;
        Contact Person(string name, string place, LeadSource src, string phone) =>
            new() { Name = name, Type = ContactType.Person, Place = place, Source = src, Phone = phone, CreatedAt = now.AddDays(-Random.Shared.Next(1, 150)) };

        var owners = new (string Name, string Vehicle, int Count, string Route, int Stage, string Details)[]
        {
            ("Fatima Saidi", "7 Seater", 1, "Mangochi–Monkey Bay", 0, "Met at Soko Taxi Rank"),
            ("Peter Jere", "Matola", 2, "Mangochi–Makawa", 0, "Referred by Yusuf"),
            ("Grace Mussa", "5 Seater", 2, "Mangochi–Monkey Bay", 1, "Wants fee explained"),
            ("Chikondi Banda", "Matola", 2, "Mangochi–Makawa", 2, "Missing: insurance, COF"),
            ("Yusuf Kalinde", "7 Seater", 1, "Mangochi–Monkey Bay", 3, "On the road"),
        };
        foreach (var o in owners)
        {
            var c = Person(o.Name, "Mangochi", LeadSource.RankVisit, "+265 99 000 0000");
            c.Cards.Add(new PipelineCard
            {
                Pipeline = Pipeline.OwnerRecruitment, Stage = o.Stage, VehicleType = o.Vehicle, VehicleCount = o.Count,
                Route = o.Route, Details = o.Details, CreatedAt = c.CreatedAt,
                WonAt = o.Stage == Stages.Last(Pipeline.OwnerRecruitment) ? now.AddDays(-12) : null
            });
            db.Contacts.Add(c);
        }

        var drivers = new (string Name, string Can, int Stage, string Details)[]
        {
            ("Kondwani Phiri", "Matola", 0, "Licence C1 · 6 yrs"),
            ("Blessings Tembo", "7 Seater", 1, "Licence B · 3 yrs"),
            ("Mphatso Gondwe", "5 Seater", 2, "Licence B · 8 yrs"),
        };
        foreach (var d in drivers)
        {
            var c = Person(d.Name, "Mangochi", LeadSource.Referral, "+265 88 000 0000");
            c.Cards.Add(new PipelineCard { Pipeline = Pipeline.DriverRecruitment, Stage = d.Stage, VehicleType = d.Can, Details = d.Details, CreatedAt = c.CreatedAt });
            db.Contacts.Add(c);
        }

        var clients = new (string Name, ClientSegment Seg, int Stage, decimal? Value, string Summary)[]
        {
            ("Boma Pharmacy", ClientSegment.Parcels, 0, null, "Daily medicine parcels"),
            ("Lakeshore Lodge", ClientSegment.CarHire, 1, null, "Guest car hire"),
            ("Mangochi Agro Supplies", ClientSegment.MonthlyAccount, 1, 1_200_000m, "Monthly goods account"),
            ("NGO field office", ClientSegment.TechBranch, 2, null, "Fleet tracking setup"),
        };
        foreach (var x in clients)
        {
            var c = new Contact { Name = x.Name, Type = ContactType.Company, Place = "Mangochi", Source = LeadSource.Referral, CreatedAt = now.AddDays(-20) };
            c.Cards.Add(new PipelineCard { Pipeline = Pipeline.BusinessClient, Stage = x.Stage, Segment = x.Seg, MonthlyValueMwk = x.Value, Summary = x.Summary });
            db.Contacts.Add(c);
        }

        db.RouteNeeds.AddRange(
            new RouteNeed { Route = "Mangochi–Monkey Bay", VehicleType = "7 Seater", Target = 5 },
            new RouteNeed { Route = "Mangochi–Monkey Bay", VehicleType = "5 Seater", Target = 4 },
            new RouteNeed { Route = "Mangochi–Makawa", VehicleType = "Matola", Target = 6 });

        db.FunderPrograms.Add(new FunderProgram { Name = "Fuze program", Website = "fuze.digital-africa.co", Kind = "Accelerator", Status = FunderStatus.Applied, NextStep = "Result awaited", Notes = "Pitch deck sent" });

        await db.SaveChangesAsync();

        var first = await db.Contacts.OrderBy(c => c.Id).FirstAsync();
        db.Reminders.Add(new Reminder { ContactId = first.Id, Title = "Call back about papers", DueAt = DateTime.UtcNow.Date.AddHours(8) });
        db.Activities.Add(new Activity { ContactId = first.Id, Kind = ActivityKind.Visit, Text = "Met at Soko Taxi Rank. Interested.", ByName = "Sample" });
        await db.SaveChangesAsync();
    }
}
