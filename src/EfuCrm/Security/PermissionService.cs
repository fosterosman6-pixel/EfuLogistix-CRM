using System.Security.Claims;
using EfuCrm.Data;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;

namespace EfuCrm.Security;

/// <summary>What one signed-in person may do, worked out from their role plus any extra access.</summary>
public sealed class EffectiveAccess
{
    public static readonly EffectiveAccess Nobody = new("", "", false, new Dictionary<string, (AccessLevel, bool)>());

    private readonly IReadOnlyDictionary<string, (AccessLevel Level, bool Approve)> _map;

    public EffectiveAccess(string userId, string displayName, bool isAdmin, IReadOnlyDictionary<string, (AccessLevel, bool)> map)
    {
        UserId = userId;
        DisplayName = displayName;
        IsAdmin = isAdmin;
        _map = map;
    }

    public string UserId { get; }
    public string DisplayName { get; }
    public bool IsAdmin { get; }

    public AccessLevel LevelOf(string featureKey) =>
        IsAdmin ? AccessLevel.Delete : _map.TryGetValue(featureKey, out var v) ? v.Level : AccessLevel.None;

    public bool Can(string featureKey, AccessLevel needed = AccessLevel.View) => LevelOf(featureKey) >= needed;

    public bool CanApprove(string featureKey) =>
        IsAdmin || (_map.TryGetValue(featureKey, out var v) && v.Approve && v.Level >= AccessLevel.View);
}

/// <summary>
/// Counts access changes for the whole app. When the admin changes a role, a person's role, extra access
/// or switches someone off, the number goes up and every open connection reloads its access.
/// </summary>
public sealed class AccessVersion
{
    private long _value;
    public long Value => Interlocked.Read(ref _value);
    public void Bump() => Interlocked.Increment(ref _value);
}

/// <summary>
/// Loads access for the current person and keeps it briefly. The copy is thrown away when any access changes
/// (see <see cref="AccessVersion"/>), and after <see cref="MaxAge"/> in any case, so a change made on another
/// server also applies within that time.
/// </summary>
public sealed class PermissionService(
    IDbContextFactory<ApplicationDbContext> dbFactory,
    AuthenticationStateProvider authState,
    AccessVersion version)
{
    public static readonly TimeSpan MaxAge = TimeSpan.FromSeconds(30);

    private EffectiveAccess? _current;
    private string? _currentFor;
    private long _loadedVersion;
    private DateTime _loadedAt;

    public async Task<EffectiveAccess> CurrentAsync()
    {
        var state = await authState.GetAuthenticationStateAsync();
        return await ForAsync(state.User);
    }

    public async Task<EffectiveAccess> ForAsync(ClaimsPrincipal user)
    {
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return EffectiveAccess.Nobody;
        var v = version.Value;
        if (_current is not null && _currentFor == userId && _loadedVersion == v && DateTime.UtcNow - _loadedAt < MaxAge)
            return _current;

        await using var db = await dbFactory.CreateDbContextAsync();
        var u = await db.Users.AsNoTracking()
            .Include(x => x.StaffRole).ThenInclude(r => r!.Permissions)
            .Include(x => x.PermissionOverrides)
            .FirstOrDefaultAsync(x => x.Id == userId);

        if (u is null || !u.IsActive) return EffectiveAccess.Nobody;

        var map = new Dictionary<string, (AccessLevel, bool)>();
        foreach (var p in u.StaffRole?.Permissions ?? Enumerable.Empty<RolePermission>())
            map[p.FeatureKey] = (p.Level, p.CanApprove);

        // Extra access for this person only: it can only add to the role, never take away.
        foreach (var o in u.PermissionOverrides)
        {
            var (lvl, appr) = map.TryGetValue(o.FeatureKey, out var cur) ? cur : (AccessLevel.None, false);
            map[o.FeatureKey] = (o.Level > lvl ? o.Level : lvl, appr || o.CanApprove);
        }

        var name = string.IsNullOrWhiteSpace(u.FullName) ? u.Email ?? "Staff" : u.FullName;
        _current = new EffectiveAccess(u.Id, name, u.StaffRole?.IsAdmin == true, map);
        _currentFor = userId;
        _loadedVersion = v;
        _loadedAt = DateTime.UtcNow;
        return _current;
    }

    /// <summary>Call after any access change: every open connection reloads before its next check.</summary>
    public void Reset()
    {
        _current = null;
        _currentFor = null;
        version.Bump();
    }
}
