using System.ComponentModel.DataAnnotations;

namespace EfuCrm.Erp;

/// <summary>Which part of the company money or work belongs to.</summary>
public enum Product { EfuLogistix, EfuChat, TechBranch, Office }

public enum MoneyKind { Income, Expense }

public enum InvoiceStatus { Draft, Sent, Paid, Cancelled }

public enum ProjectService { Software, DataScience, FleetSolutions, ITSupport }

public enum ProjectStage { Quote, QuoteSent, InProgress, InvoiceSent, Done, Monthly }

public enum Branch { Logistics, Technology, Both }

public enum Contract { Permanent, Contract, PartTime }

public enum TodayStatus { AtWork, Remote, Off, Field }

public enum LeaveKind { Annual, Sick, Family, Unpaid }

public enum LeaveStatus { Waiting, Approved, Declined }

public enum AssetType { Computer, Phone, Office, Vehicle, Branding, Other }

/// <summary>One amount in or out. Paid invoices add their income here automatically.</summary>
public class MoneyEntry
{
    public int Id { get; set; }
    public DateOnly Day { get; set; }
    public MoneyKind Kind { get; set; }
    public Product Product { get; set; }
    [MaxLength(60)] public string Category { get; set; } = "";
    [MaxLength(200)] public string Description { get; set; } = "";
    public decimal Amount { get; set; }
    public int? InvoiceId { get; set; }
    [MaxLength(120)] public string? AddedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>A bill to a client. Numbers run INV-0001, INV-0002…</summary>
public class Invoice
{
    public int Id { get; set; }
    [MaxLength(20)] public string Number { get; set; } = "";
    [MaxLength(160)] public string ClientName { get; set; } = "";
    public int? ContactId { get; set; }
    public int? ProjectId { get; set; }
    [MaxLength(200)] public string For { get; set; } = "";
    public Product Product { get; set; }
    public decimal Amount { get; set; }
    public DateOnly IssuedOn { get; set; }
    public DateOnly? DueOn { get; set; }
    public InvoiceStatus Status { get; set; } = InvoiceStatus.Draft;
    public DateOnly? PaidOn { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>One line on the tax card (VAT, PAYE, next filing date…), set with the accountant.</summary>
public class TaxItem
{
    public int Id { get; set; }
    [MaxLength(80)] public string Name { get; set; } = "";
    [MaxLength(120)] public string Value { get; set; } = "";
    public int Order { get; set; }
}

/// <summary>Technology-branch work: quote → tasks → hours → invoice.</summary>
public class Project
{
    public int Id { get; set; }
    [MaxLength(160)] public string Name { get; set; } = "";
    [MaxLength(160)] public string ClientName { get; set; } = "";
    public int? ContactId { get; set; }
    public ProjectService Service { get; set; }
    public ProjectStage Stage { get; set; } = ProjectStage.Quote;
    /// <summary>Whole project value, or the monthly fee for Monthly work.</summary>
    public decimal? Value { get; set; }
    /// <summary>Price per hour used when hours are sent to an invoice.</summary>
    public decimal HourlyRate { get; set; }
    public decimal Billed { get; set; }
    public DateOnly? Due { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime StageChangedAt { get; set; } = DateTime.UtcNow;
    public List<ProjectTask> Tasks { get; set; } = [];
    public List<TimeEntry> Hours { get; set; } = [];
}

public class ProjectTask
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    [MaxLength(200)] public string Title { get; set; } = "";
    public bool Done { get; set; }
    public int Order { get; set; }
}

public class TimeEntry
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    [MaxLength(120)] public string Person { get; set; } = "";
    [MaxLength(450)] public string? UserId { get; set; }
    public DateOnly Day { get; set; }
    public decimal Hours { get; set; }
    [MaxLength(200)] public string? Note { get; set; }
    public int? InvoiceId { get; set; }
}

/// <summary>An office staff member (drivers are not here: they are managed in the fleet app).</summary>
public class StaffMember
{
    public int Id { get; set; }
    [MaxLength(120)] public string Name { get; set; } = "";
    [MaxLength(120)] public string JobTitle { get; set; } = "";
    public Branch Branch { get; set; }
    public Contract Contract { get; set; }
    public int LeaveDaysPerYear { get; set; } = 18;
    public TodayStatus Today { get; set; }
    /// <summary>Monthly gross pay; shown only to people with payroll access.</summary>
    public decimal? MonthlyGross { get; set; }
    /// <summary>The person's sign-in account, so they can see their own record and leave.</summary>
    [MaxLength(450)] public string? UserId { get; set; }
    [MaxLength(20)] public string? Phone { get; set; }
    public bool Active { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class LeaveRequest
{
    public int Id { get; set; }
    public int StaffMemberId { get; set; }
    public StaffMember? Staff { get; set; }
    public LeaveKind Kind { get; set; }
    public DateOnly From { get; set; }
    public DateOnly To { get; set; }
    public int Days { get; set; }
    [MaxLength(300)] public string? Note { get; set; }
    public LeaveStatus Status { get; set; } = LeaveStatus.Waiting;
    [MaxLength(120)] public string? DecidedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>Something the company owns, and who has it.</summary>
public class Asset
{
    public int Id { get; set; }
    [MaxLength(160)] public string Name { get; set; } = "";
    public AssetType Type { get; set; }
    public int? HolderStaffId { get; set; }
    public StaffMember? Holder { get; set; }
    /// <summary>Where it is when no one person has it (e.g. "Office", "Office front").</summary>
    [MaxLength(120)] public string? Place { get; set; }
    [MaxLength(80)] public string Condition { get; set; } = "Good";
    public bool NeedsAttention { get; set; }
    public decimal? Value { get; set; }
    public DateOnly? NextDate { get; set; }
    [MaxLength(120)] public string? NextNote { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class AssetHandover
{
    public int Id { get; set; }
    public int AssetId { get; set; }
    public int? ToStaffId { get; set; }
    [MaxLength(120)] public string ToName { get; set; } = "";
    [MaxLength(120)] public string ByName { get; set; } = "";
    public DateTime At { get; set; } = DateTime.UtcNow;
}

public static class ErpText
{
    public static string Label(this Product p) => p switch
    {
        Product.EfuLogistix => "EfuLogistix",
        Product.EfuChat => "EfuChat",
        Product.TechBranch => "Technology branch",
        _ => "Office"
    };

    public static string Label(this ProjectService s) => s switch
    {
        ProjectService.DataScience => "Data science",
        ProjectService.FleetSolutions => "Fleet solutions",
        ProjectService.ITSupport => "IT support",
        _ => "Software"
    };

    public static string Label(this ProjectStage s) => s switch
    {
        ProjectStage.QuoteSent => "Quote sent",
        ProjectStage.InProgress => "In progress",
        ProjectStage.InvoiceSent => "Invoice sent",
        ProjectStage.Monthly => "Monthly",
        ProjectStage.Done => "Done",
        _ => "Quote"
    };

    public static string Label(this TodayStatus s) => s switch
    {
        TodayStatus.AtWork => "At work",
        TodayStatus.Remote => "Remote",
        TodayStatus.Field => "In the field",
        _ => "Off today"
    };

    public static string Label(this Contract c) => c == Contract.PartTime ? "Part time" : c.ToString();

    /// <summary>Working days (Mon–Fri) from one day to another, both included.</summary>
    public static int WorkDays(DateOnly from, DateOnly to)
    {
        if (to < from) return 0;
        var n = 0;
        for (var d = from; d <= to; d = d.AddDays(1))
            if (d.DayOfWeek is not DayOfWeek.Saturday and not DayOfWeek.Sunday) n++;
        return n;
    }

    /// <summary>Chart-friendly millions, e.g. 4.65.</summary>
    public static double Millions(decimal v) => (double)Math.Round(v / 1_000_000m, 2);

    public static string Short(decimal v) =>
        Math.Abs(v) >= 1_000_000 ? $"MWK {v / 1_000_000m:0.##}m" : $"MWK {v:#,0}";
}
