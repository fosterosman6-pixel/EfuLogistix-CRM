namespace EfuCrm.Crm;

/// <summary>Stage names for each pipeline, in order. The last stage is the "won" stage.</summary>
public static class Stages
{
    public static readonly IReadOnlyList<string> Owners = ["Approached", "Interested", "Papers pending", "Signed up"];
    public static readonly IReadOnlyList<string> Drivers = ["Applied", "Documents checked", "Interviewed", "Hired"];
    public static readonly IReadOnlyList<string> Clients = ["Lead", "Proposal sent", "Negotiating", "Won"];

    public static IReadOnlyList<string> For(Pipeline p) => p switch
    {
        Pipeline.OwnerRecruitment => Owners,
        Pipeline.DriverRecruitment => Drivers,
        _ => Clients
    };

    public static int Last(Pipeline p) => For(p).Count - 1;

    public static string Name(Pipeline p, int stage)
    {
        var list = For(p);
        return stage >= 0 && stage < list.Count ? list[stage] : "?";
    }

    /// <summary>Navy-to-lime colours used for stages on charts and dots (brand tokens).</summary>
    public static readonly string[] Colours = ["#C9D3E8", "#7F95C4", "#1E3A78", "#A6D41C"];

    public static readonly IReadOnlyList<string> VehicleTypes =
        ["5 Seater", "7 Seater", "Minibus", "Matola", "Pickup", "Lorry", "Truck", "Taxi", "Kabaza"];

    public static string Label(this LeadSource s) => s switch
    {
        LeadSource.RankVisit => "Rank visits",
        LeadSource.Referral => "Referrals",
        LeadSource.Signboard => "Office signboard",
        LeadSource.SocialMedia => "Facebook / WhatsApp",
        LeadSource.SmsCampaign => "SMS campaigns",
        LeadSource.WalkIn => "Walk-in at office",
        _ => "Other"
    };

    public static string Label(this ClientSegment s) => s switch
    {
        ClientSegment.Parcels => "Parcels",
        ClientSegment.CarHire => "Car hire",
        ClientSegment.MonthlyAccount => "Monthly account",
        _ => "Tech branch"
    };

    public static string Label(this CampaignAudience a) => a switch
    {
        CampaignAudience.VehicleOwners => "Vehicle owners",
        CampaignAudience.Drivers => "Drivers",
        CampaignAudience.Passengers => "Passengers",
        _ => "Business clients"
    };

    public static string Label(this CampaignChannel c) => c switch
    {
        CampaignChannel.Sms => "SMS",
        CampaignChannel.EfuChat => "EfuChat message",
        _ => "EfuChat, then SMS for the rest"
    };

    public static string Label(this CampaignStatus s) => s switch
    {
        CampaignStatus.WaitingApproval => "Waiting approval",
        _ => s.ToString()
    };

    public static string Mwk(decimal? v) => v is null ? "—" : $"MWK {v.Value:#,0}";
}
