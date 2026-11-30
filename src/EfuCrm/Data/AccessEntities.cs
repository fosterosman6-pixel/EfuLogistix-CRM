using System.ComponentModel.DataAnnotations;
using EfuCrm.Security;

namespace EfuCrm.Data;

/// <summary>A job role such as "Marketing & recruiting officer", with access per feature.</summary>
public class StaffRole
{
    public int Id { get; set; }

    [MaxLength(80)]
    public string Name { get; set; } = "";

    [MaxLength(200)]
    public string Description { get; set; } = "";

    /// <summary>Admin roles can do everything, whatever the table says.</summary>
    public bool IsAdmin { get; set; }

    public List<RolePermission> Permissions { get; set; } = [];
    public List<ApplicationUser> Users { get; set; } = [];
}

public class RolePermission
{
    public int Id { get; set; }
    public int StaffRoleId { get; set; }
    public StaffRole? StaffRole { get; set; }

    [MaxLength(64)]
    public string FeatureKey { get; set; } = "";

    public AccessLevel Level { get; set; }
    public bool CanApprove { get; set; }
}

/// <summary>Extra access for one person only, on top of their role.</summary>
public class UserPermissionOverride
{
    public int Id { get; set; }

    [MaxLength(450)]
    public string UserId { get; set; } = "";
    public ApplicationUser? User { get; set; }

    [MaxLength(64)]
    public string FeatureKey { get; set; } = "";

    public AccessLevel Level { get; set; }
    public bool CanApprove { get; set; }
}

/// <summary>Who changed whose access, and when.</summary>
public class AccessChangeLog
{
    public int Id { get; set; }
    public DateTime At { get; set; } = DateTime.UtcNow;

    [MaxLength(120)]
    public string ByName { get; set; } = "";

    [MaxLength(400)]
    public string Text { get; set; } = "";
}
