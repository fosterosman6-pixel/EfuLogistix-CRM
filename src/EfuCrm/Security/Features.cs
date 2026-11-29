namespace EfuCrm.Security;

/// <summary>How much a person can do with one feature. Higher levels include the lower ones.</summary>
public enum AccessLevel
{
    None = 0,
    View = 1,
    Edit = 2,
    Delete = 3
}

/// <summary>One switchable feature of the back office. The admin sets access per role and per person.</summary>
public sealed record FeatureInfo(string Key, string Section, string Name, bool HasApprove = false, string? Note = null);

/// <summary>
/// Every feature that can be switched on or off for a role. Keys are constants so pages can use
/// them in attributes: <c>@attribute [Feature(Features.Owners)]</c>.
/// </summary>
public static class Features
{
    // CRM
    public const string Dashboard = "crm.dashboard";
    public const string Contacts = "crm.contacts";
    public const string Owners = "crm.owners";
    public const string Drivers = "crm.drivers";
    public const string Clients = "crm.clients";
    public const string Marketing = "crm.marketing";
    public const string Funders = "crm.funders";

    // ERP
    public const string FinanceMoney = "finance.money";
    public const string FinanceInvoices = "finance.invoices";
    public const string FinanceTax = "finance.tax";
    public const string Projects = "projects.work";
    public const string StaffOwnLeave = "staff.ownleave";
    public const string StaffPayroll = "staff.payroll";
    public const string AssetsOwn = "assets.own";

    // Apps
    public const string Apps = "apps.health";
    public const string AppsPeople = "apps.people";

    // Admin
    public const string Roles = "admin.roles";

    public const string SectionCrm = "CRM";
    public const string SectionFinance = "Finance";
    public const string SectionProjects = "Projects";
    public const string SectionStaff = "Office staff";
    public const string SectionAssets = "Assets";
    public const string SectionApps = "Apps";
    public const string SectionAdmin = "Admin";

    public static readonly IReadOnlyList<FeatureInfo> All =
    [
        new(Dashboard, SectionCrm, "Dashboard"),
        new(Contacts, SectionCrm, "Contacts & companies"),
        new(Owners, SectionCrm, "Owner recruitment"),
        new(Drivers, SectionCrm, "Driver recruitment"),
        new(Clients, SectionCrm, "Business clients", Note: "Prices and contracts need Delete level"),
        new(Marketing, SectionCrm, "Marketing · SMS campaigns", HasApprove: true, Note: "Campaigns need approval before sending"),
        new(Funders, SectionCrm, "Funders & programs"),

        new(FinanceMoney, SectionFinance, "Income and expenses"),
        new(FinanceInvoices, SectionFinance, "Invoices", HasApprove: true),
        new(FinanceTax, SectionFinance, "Tax (MRA)"),

        new(Projects, SectionProjects, "Projects and hours"),

        new(StaffOwnLeave, SectionStaff, "Own leave requests", Note: "Sees only their own record and leave"),
        new(StaffPayroll, SectionStaff, "Payroll", Note: "View: all staff and pay. Add & edit: manage staff and approve leave"),

        new(AssetsOwn, SectionAssets, "Assets", Note: "View: only items signed out to them. Add & edit: all items and hand-overs"),

        new(Apps, SectionApps, "Apps (EfuLogistix, EfuChat)", Note: "Daily numbers and what needs attention"),
        new(AppsPeople, SectionApps, "Across our apps on contact pages", Note: "Trips, EfuChat use and opt-ins per person"),

        new(Roles, SectionAdmin, "Roles & access"),
    ];

    public static FeatureInfo? Find(string key) => All.FirstOrDefault(f => f.Key == key);

    public static IEnumerable<IGrouping<string, FeatureInfo>> BySection() => All.GroupBy(f => f.Section);
}
