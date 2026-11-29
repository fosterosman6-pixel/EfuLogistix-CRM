using Microsoft.AspNetCore.Identity;

namespace EfuCrm.Data;

/// <summary>A staff member who signs in to the back office.</summary>
public class ApplicationUser : IdentityUser
{
    [PersonalData]
    public string FullName { get; set; } = "";

    public int? StaffRoleId { get; set; }
    public StaffRole? StaffRole { get; set; }

    /// <summary>Switched-off staff cannot sign in.</summary>
    public bool IsActive { get; set; } = true;

    public List<UserPermissionOverride> PermissionOverrides { get; set; } = [];
}
