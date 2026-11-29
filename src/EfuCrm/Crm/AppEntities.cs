using System.ComponentModel.DataAnnotations;

namespace EfuCrm.Crm;

/// <summary>The company's apps the back office reads from.</summary>
public enum ProductApp { EfuLogistix, EfuChat }

/// <summary>One number for one app on one day, e.g. EfuLogistix · 2026-11-29 · trips_completed = 184.</summary>
public class AppStat
{
    public int Id { get; set; }
    public ProductApp App { get; set; }
    public DateOnly Day { get; set; }

    [MaxLength(40)]
    public string Key { get; set; } = "";

    public decimal Value { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>Whether the last hourly read from an app worked.</summary>
public class AppSyncState
{
    public int Id { get; set; }
    public ProductApp App { get; set; }
    public DateTime? LastSuccessAt { get; set; }
    public DateTime? LastTryAt { get; set; }

    [MaxLength(400)]
    public string? LastError { get; set; }
}

/// <summary>
/// A person as one app knows them, matched to CRM contacts by phone number.
/// Holds only a short summary, never chats or trip details.
/// </summary>
public class AppPerson
{
    public int Id { get; set; }
    public ProductApp App { get; set; }

    /// <summary>Phone in local form, e.g. 0991234567.</summary>
    [MaxLength(20)]
    public string Phone { get; set; } = "";

    [MaxLength(120)]
    public string? Name { get; set; }

    /// <summary>EfuLogistix: passenger, driver, owner. EfuChat: user or business.</summary>
    [MaxLength(30)]
    public string? Role { get; set; }

    public DateTime? JoinedAt { get; set; }
    public DateTime? LastActiveAt { get; set; }

    /// <summary>EfuLogistix: trips or bookings. EfuChat: Market listings.</summary>
    public int Count { get; set; }

    /// <summary>Said yes to messages from EfuLogistix and Technologies in this app.</summary>
    public bool MessagesConsent { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public static class AppStatKeys
{
    // EfuLogistix
    public const string TripsCompleted = "trips_completed";
    public const string TripMoney = "trip_money";
    public const string SeatBookings = "seat_bookings";
    public const string Commission = "commission";
    public const string DriversOnDuty = "drivers_on_duty";
    public const string LowBalanceOwners = "low_balance_owners";
    public const string FailedTrips = "failed_trips";
    public const string PapersToCheck = "papers_to_check";

    // EfuChat
    public const string ActiveUsers = "active_users";
    public const string ListingsNew = "listings_new";
    public const string ListingsPending = "listings_pending";
    public const string ReportsOpen = "reports_open";
    public const string MarketFees = "market_fees";

    // Both
    public const string NewUsers = "new_users";
    public const string AppErrors = "app_errors";
    public const string MessagesOptedIn = "messages_opted_in";

    /// <summary>Turns a phone into local form (0 + 9 digits) so the apps and the CRM match.</summary>
    public static string NormalizePhone(string? phone)
    {
        var d = new string((phone ?? "").Where(char.IsDigit).ToArray());
        if (d.StartsWith("00")) d = d[2..]; // 00265… is the same as +265…
        if (d.StartsWith("265") && d.Length == 12) return "0" + d[3..];
        if (d.Length == 9) return "0" + d;
        return d;
    }
}
