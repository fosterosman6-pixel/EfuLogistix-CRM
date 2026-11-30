namespace EfuCrm.Crm;

/// <summary>
/// Malawi time (UTC+2, no daylight saving). The servers run on UTC, so every date the office sees
/// or types goes through here instead of the server's own clock.
/// </summary>
public static class MalawiTime
{
    public static readonly TimeZoneInfo Zone = Find();

    private static TimeZoneInfo Find()
    {
        foreach (var id in new[] { "Africa/Blantyre", "South Africa Standard Time" })
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
            catch (TimeZoneNotFoundException) { }
            catch (InvalidTimeZoneException) { }
        }
        return TimeZoneInfo.CreateCustomTimeZone("Malawi", TimeSpan.FromHours(2), "Malawi", "Malawi");
    }

    public static DateTime Now => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Zone);
    public static DateTime Today => Now.Date;
    public static DateOnly TodayDate => DateOnly.FromDateTime(Now);

    /// <summary>A stored UTC time shown in Malawi time.</summary>
    public static DateTime ToMalawi(this DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(utc.Kind == DateTimeKind.Local ? utc.ToUniversalTime() : DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone);

    /// <summary>A day and time typed in Malawi, turned into UTC for saving.</summary>
    public static DateTime ToUtc(DateTime malawi) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(malawi, DateTimeKind.Unspecified), Zone);
}
