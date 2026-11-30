using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using EfuCrm.Data;

namespace Microsoft.AspNetCore.Routing;

internal static class IdentityComponentsEndpointRouteBuilderExtensions
{
    // Staff accounts are made by the admin, so only sign-out needs an endpoint.
    public static IEndpointConventionBuilder MapAdditionalIdentityEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var accountGroup = endpoints.MapGroup("/Account");

        accountGroup.MapPost("/Logout", async (
            ClaimsPrincipal user,
            SignInManager<ApplicationUser> signInManager,
            [FromForm] string? returnUrl) =>
        {
            await signInManager.SignOutAsync();
            var target = returnUrl ?? "";
            // Only local paths: no "//host" or "/\host" tricks.
            if (target.StartsWith('/') || target.StartsWith('\\') || target.Contains("://", StringComparison.Ordinal)) target = "";
            return TypedResults.LocalRedirect($"~/{target}");
        });

        return accountGroup;
    }
}
