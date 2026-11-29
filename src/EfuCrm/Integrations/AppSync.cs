using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using EfuCrm.Crm;
using EfuCrm.Data;
using Microsoft.EntityFrameworkCore;

namespace EfuCrm.Integrations;

/// <summary>
/// Where to read each app's summary. Set in Azure App Service settings, e.g.
/// Apps__EfuLogistix__SummaryUrl, Apps__EfuLogistix__ApiKey, Apps__EfuLogistix__ErpKey.
/// Keys are never stored in code.
/// </summary>
public sealed class AppEndpointOptions
{
    /// <summary>EfuLogistix: https://PROJECT.supabase.co/rest/v1/rpc/erp_summary. EfuChat: the erpSummary function URL.</summary>
    public string? SummaryUrl { get; set; }

    /// <summary>EfuLogistix: .../rpc/erp_people. EfuChat: the erpPeople function URL.</summary>
    public string? PeopleUrl { get; set; }

    /// <summary>EfuLogistix only: the public (anon) API key the database needs on every request.</summary>
    public string? ApiKey { get; set; }

    /// <summary>The shared secret that both sides know. Only the back office and the app have it.</summary>
    public string? ErpKey { get; set; }

    /// <summary>Address of the app's own admin panel, for the "Open admin" button.</summary>
    public string? AdminUrl { get; set; }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(SummaryUrl) && !string.IsNullOrWhiteSpace(ErpKey);
}

public sealed class AppsOptions
{
    public AppEndpointOptions EfuLogistix { get; set; } = new();
    public AppEndpointOptions EfuChat { get; set; } = new();

    /// <summary>How often to read the apps, in minutes. Default: every hour.</summary>
    public int EveryMinutes { get; set; } = 60;

    public AppEndpointOptions For(ProductApp app) => app == ProductApp.EfuLogistix ? EfuLogistix : EfuChat;
}

/// <summary>What both apps send back from their summary endpoint.</summary>
public sealed class SummaryResponse
{
    [JsonPropertyName("day")] public DateOnly Day { get; set; }
    [JsonPropertyName("stats")] public Dictionary<string, decimal> Stats { get; set; } = new();
}

public sealed class PersonRow
{
    [JsonPropertyName("phone")] public string? Phone { get; set; }
    [JsonPropertyName("name")] public string? Name { get; set; }
    [JsonPropertyName("role")] public string? Role { get; set; }
    [JsonPropertyName("joined_at")] public DateTime? JoinedAt { get; set; }
    [JsonPropertyName("last_active_at")] public DateTime? LastActiveAt { get; set; }
    [JsonPropertyName("count")] public int Count { get; set; }
    [JsonPropertyName("messages_consent")] public bool MessagesConsent { get; set; }
}

/// <summary>Reads both apps. Read-only: it never changes anything inside the apps.</summary>
public sealed class AppSyncService(
    HttpClient http,
    IDbContextFactory<ApplicationDbContext> dbFactory,
    Microsoft.Extensions.Options.IOptionsMonitor<AppsOptions> options,
    ILogger<AppSyncService> log)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task SyncAllAsync(CancellationToken ct)
    {
        foreach (var app in Enum.GetValues<ProductApp>())
            await SyncAsync(app, ct);
    }

    public async Task SyncAsync(ProductApp app, CancellationToken ct)
    {
        var cfg = options.CurrentValue.For(app);
        if (!cfg.IsConfigured) return;

        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var state = await db.AppSyncStates.FirstOrDefaultAsync(s => s.App == app, ct);
        if (state is null) db.AppSyncStates.Add(state = new AppSyncState { App = app });
        state.LastTryAt = DateTime.UtcNow;

        try
        {
            // Today and yesterday, so late-arriving numbers for yesterday are corrected.
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            foreach (var day in new[] { today.AddDays(-1), today })
            {
                var summary = await PostAsync<SummaryResponse>(app, cfg, cfg.SummaryUrl!, new { p_day = day.ToString("yyyy-MM-dd") }, ct);
                if (summary is null) continue;
                var existing = await db.AppStats.Where(s => s.App == app && s.Day == day).ToListAsync(ct);
                foreach (var (key, value) in summary.Stats)
                {
                    var row = existing.FirstOrDefault(s => s.Key == key);
                    if (row is null) db.AppStats.Add(new AppStat { App = app, Day = day, Key = key, Value = value });
                    else { row.Value = value; row.UpdatedAt = DateTime.UtcNow; }
                }
            }

            if (!string.IsNullOrWhiteSpace(cfg.PeopleUrl))
            {
                var since = state.LastSuccessAt?.AddHours(-2) ?? DateTime.UnixEpoch;
                var people = await PostAsync<List<PersonRow>>(app, cfg, cfg.PeopleUrl, new { p_since = since.ToString("O") }, ct) ?? [];
                var phones = people.Select(p => AppStatKeys.NormalizePhone(p.Phone)).Where(p => p.Length >= 9).Distinct().ToList();
                var known = await db.AppPeople.Where(p => p.App == app && phones.Contains(p.Phone)).ToDictionaryAsync(p => p.Phone, ct);
                foreach (var p in people)
                {
                    var phone = AppStatKeys.NormalizePhone(p.Phone);
                    if (phone.Length < 9) continue;
                    if (!known.TryGetValue(phone, out var row))
                    {
                        row = new AppPerson { App = app, Phone = phone };
                        db.AppPeople.Add(row);
                        known[phone] = row;
                    }
                    row.Name = p.Name;
                    row.Role = p.Role;
                    row.JoinedAt = p.JoinedAt;
                    row.LastActiveAt = p.LastActiveAt;
                    row.Count = p.Count;
                    row.MessagesConsent = p.MessagesConsent;
                    row.UpdatedAt = DateTime.UtcNow;
                }
            }

            state.LastSuccessAt = DateTime.UtcNow;
            state.LastError = null;
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or TaskCanceledException)
        {
            log.LogWarning(ex, "Reading {App} failed", app);
            state.LastError = ex.Message.Length > 380 ? ex.Message[..380] : ex.Message;
        }

        await db.SaveChangesAsync(ct);
    }

    private async Task<T?> PostAsync<T>(ProductApp app, AppEndpointOptions cfg, string url, object body, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = JsonContent.Create(app == ProductApp.EfuLogistix
                ? Merge(body, new { p_key = cfg.ErpKey })   // database function takes the key as an argument
                : body)
        };
        if (app == ProductApp.EfuLogistix && !string.IsNullOrWhiteSpace(cfg.ApiKey))
        {
            req.Headers.Add("apikey", cfg.ApiKey);
            req.Headers.Authorization = new("Bearer", cfg.ApiKey);
        }
        if (app == ProductApp.EfuChat) req.Headers.Add("X-Erp-Key", cfg.ErpKey);

        using var res = await http.SendAsync(req, ct);
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<T>(Json, ct);
    }

    private static Dictionary<string, object?> Merge(object a, object b)
    {
        var d = new Dictionary<string, object?>();
        foreach (var o in new[] { a, b })
            foreach (var p in o.GetType().GetProperties())
                d[p.Name] = p.GetValue(o);
        return d;
    }
}

/// <summary>Runs the read every hour in the background.</summary>
public sealed class AppSyncWorker(IServiceProvider services, Microsoft.Extensions.Options.IOptionsMonitor<AppsOptions> options, ILogger<AppSyncWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken); // let the app start first
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = services.CreateScope();
                await scope.ServiceProvider.GetRequiredService<AppSyncService>().SyncAllAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "App sync failed");
            }
            await Task.Delay(TimeSpan.FromMinutes(Math.Max(5, options.CurrentValue.EveryMinutes)), stoppingToken);
        }
    }
}
