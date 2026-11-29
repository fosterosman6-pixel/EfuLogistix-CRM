using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EfuCrm.Crm;

public enum ContactType { Person, Company, Funder }

public enum LeadSource { RankVisit, Referral, Signboard, SocialMedia, SmsCampaign, WalkIn, Other }

public enum Pipeline { OwnerRecruitment, DriverRecruitment, BusinessClient }

public enum ClientSegment { Parcels, CarHire, MonthlyAccount, TechBranch }

public enum ActivityKind { Note, Call, WhatsApp, Visit, Sms, StageChange }

public enum FunderStatus { Researching, Preparing, Applied, Interview, Won, Lost }

public enum CampaignStatus { Draft, WaitingApproval, Scheduled, Sent, Declined }

public enum CampaignAudience { VehicleOwners, Drivers, Passengers, BusinessClients }

/// <summary>How a campaign reaches people. EfuChat messages are free; SMS reaches people without EfuChat.</summary>
public enum CampaignChannel { Sms, EfuChat, EfuChatThenSms }

/// <summary>A person, company or funder you are growing the business with.</summary>
public class Contact
{
    public int Id { get; set; }

    [MaxLength(120)]
    public string Name { get; set; } = "";

    public ContactType Type { get; set; }

    /// <summary>For a person: who they work for. For a company: the main contact person.</summary>
    [MaxLength(120)]
    public string? Organisation { get; set; }

    [MaxLength(30)]
    public string? Phone { get; set; }

    [MaxLength(30)]
    public string? WhatsApp { get; set; }

    [MaxLength(160)]
    public string? Email { get; set; }

    [MaxLength(120)]
    public string? Place { get; set; }

    [MaxLength(30)]
    public string Language { get; set; } = "Chichewa";

    public LeadSource Source { get; set; } = LeadSource.Other;

    /// <summary>The person said yes to SMS marketing.</summary>
    public bool SmsConsent { get; set; }

    [MaxLength(450)]
    public string? OwnerUserId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<PipelineCard> Cards { get; set; } = [];
    public List<Activity> Activities { get; set; } = [];
    public List<Reminder> Reminders { get; set; } = [];
}

/// <summary>A contact's place in one pipeline: owner recruitment, driver recruitment or business clients.</summary>
public class PipelineCard
{
    public int Id { get; set; }
    public int ContactId { get; set; }
    public Contact? Contact { get; set; }

    public Pipeline Pipeline { get; set; }

    /// <summary>Index into <see cref="Stages.For"/> for this pipeline.</summary>
    public int Stage { get; set; }

    [MaxLength(40)]
    public string? VehicleType { get; set; }

    public int VehicleCount { get; set; } = 1;

    [MaxLength(80)]
    public string? Route { get; set; }

    public ClientSegment? Segment { get; set; }

    [MaxLength(200)]
    public string? Summary { get; set; }

    /// <summary>For owners: papers still missing. For drivers: licence class and years.</summary>
    [MaxLength(200)]
    public string? Details { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal? MonthlyValueMwk { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime StageChangedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Set when the card first reaches the last stage (signed up / hired / won).</summary>
    public DateTime? WonAt { get; set; }
}

public class Activity
{
    public int Id { get; set; }
    public int ContactId { get; set; }
    public Contact? Contact { get; set; }

    public ActivityKind Kind { get; set; }

    [MaxLength(1000)]
    public string Text { get; set; } = "";

    public int? Minutes { get; set; }

    public DateTime At { get; set; } = DateTime.UtcNow;

    [MaxLength(120)]
    public string ByName { get; set; } = "";
}

public class Reminder
{
    public int Id { get; set; }
    public int ContactId { get; set; }
    public Contact? Contact { get; set; }

    [MaxLength(200)]
    public string Title { get; set; } = "";

    public DateTime DueAt { get; set; }
    public bool Done { get; set; }

    [MaxLength(450)]
    public string? AssignedUserId { get; set; }
}

/// <summary>How many vehicles of one type a route still needs (drives "Vehicles needed").</summary>
public class RouteNeed
{
    public int Id { get; set; }

    [MaxLength(80)]
    public string Route { get; set; } = "";

    [MaxLength(40)]
    public string VehicleType { get; set; } = "";

    public int Target { get; set; }
}

public class FunderProgram
{
    public int Id { get; set; }

    [MaxLength(160)]
    public string Name { get; set; } = "";

    [MaxLength(200)]
    public string? Website { get; set; }

    [MaxLength(40)]
    public string Kind { get; set; } = "Grant";

    [MaxLength(40)]
    public string ForBranch { get; set; } = "EfuLogistix";

    public FunderStatus Status { get; set; }
    public DateTime? Deadline { get; set; }

    [MaxLength(200)]
    public string? NextStep { get; set; }

    [MaxLength(1000)]
    public string? Notes { get; set; }
}

public class SmsCampaign
{
    public int Id { get; set; }

    [MaxLength(120)]
    public string Name { get; set; } = "";

    public CampaignAudience Audience { get; set; }

    public CampaignChannel Channel { get; set; } = CampaignChannel.EfuChatThenSms;

    [MaxLength(30)]
    public string Language { get; set; } = "Chichewa";

    [MaxLength(480)]
    public string Message { get; set; } = "";

    public DateTime? SendAt { get; set; }
    public CampaignStatus Status { get; set; }

    public int SentCount { get; set; }
    public int Replies { get; set; }
    public int SignUps { get; set; }

    [MaxLength(120)]
    public string CreatedByName { get; set; } = "";

    [MaxLength(120)]
    public string? ApprovedByName { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class RankVisit
{
    public int Id { get; set; }

    [MaxLength(120)]
    public string Place { get; set; } = "";

    [MaxLength(200)]
    public string Purpose { get; set; } = "";

    public DateTime Date { get; set; }
    public bool Done { get; set; }
    public int LeadsFound { get; set; }

    [MaxLength(120)]
    public string ByName { get; set; } = "";
}
