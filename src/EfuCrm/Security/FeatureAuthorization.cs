using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace EfuCrm.Security;

/// <summary>
/// Protects a page by feature: <c>@attribute [Feature(Features.Owners)]</c> or
/// <c>@attribute [Feature(Features.Roles, AccessLevel.Edit)]</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class FeatureAttribute : AuthorizeAttribute
{
    public const string Prefix = "Feature:";

    public FeatureAttribute(string featureKey, AccessLevel level = AccessLevel.View)
    {
        Policy = $"{Prefix}{featureKey}:{level}";
    }
}

public sealed record FeatureRequirement(string FeatureKey, AccessLevel Level) : IAuthorizationRequirement;

/// <summary>Builds a policy on the fly for any "Feature:key:Level" name.</summary>
public sealed class FeaturePolicyProvider(IOptions<AuthorizationOptions> options) : DefaultAuthorizationPolicyProvider(options)
{
    public override async Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        if (policyName.StartsWith(FeatureAttribute.Prefix, StringComparison.Ordinal))
        {
            var parts = policyName[FeatureAttribute.Prefix.Length..].Split(':');
            if (parts.Length == 2 && Enum.TryParse<AccessLevel>(parts[1], out var level))
            {
                return new AuthorizationPolicyBuilder()
                    .RequireAuthenticatedUser()
                    .AddRequirements(new FeatureRequirement(parts[0], level))
                    .Build();
            }
        }
        return await base.GetPolicyAsync(policyName);
    }
}

public sealed class FeatureHandler(PermissionService permissions) : AuthorizationHandler<FeatureRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, FeatureRequirement requirement)
    {
        var access = await permissions.ForAsync(context.User);
        if (access.Can(requirement.FeatureKey, requirement.Level))
            context.Succeed(requirement);
    }
}
