using EfuCrm.Components;
using EfuCrm.Components.Account;
using EfuCrm.Data;
using EfuCrm.Integrations;
using EfuCrm.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MudBlazor.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddMudServices();

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<IdentityUserAccessor>();
builder.Services.AddScoped<IdentityRedirectManager>();
builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();

builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = IdentityConstants.ApplicationScheme;
        options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
    })
    .AddIdentityCookies();

// Feature-by-feature access set by the admin on the Roles & access page.
builder.Services.AddAuthorization();
builder.Services.AddSingleton<IAuthorizationPolicyProvider, FeaturePolicyProvider>();
builder.Services.AddScoped<IAuthorizationHandler, FeatureHandler>();
builder.Services.AddSingleton<AccessVersion>();
builder.Services.AddScoped<PermissionService>();

// PostgreSQL database. In Azure App Service, set the "DefaultConnection" connection string.
// Dates keep the earlier behaviour (stored without a time zone), so no stored or shown time shifts.
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContextFactory<ApplicationDbContext>(options =>
    options.UseNpgsql(connectionString, pg => pg
        .EnableRetryOnFailure()
        .MigrationsHistoryTable("__EFMigrationsHistory", ApplicationDbContext.Schema)));
builder.Services.AddScoped(sp => sp.GetRequiredService<IDbContextFactory<ApplicationDbContext>>().CreateDbContext());
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddIdentityCore<ApplicationUser>(options =>
    {
        // Staff accounts are created by the admin, so no public sign-up or email confirmation step.
        options.SignIn.RequireConfirmedAccount = true;
        options.Password.RequiredLength = 10;
        options.Lockout.MaxFailedAccessAttempts = 5;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();


// Read EfuLogistix and EfuChat every hour (read-only). Settings: Apps__EfuLogistix__*, Apps__EfuChat__*.
builder.Services.Configure<AppsOptions>(builder.Configuration.GetSection("Apps"));
builder.Services.AddHttpClient<AppSyncService>(c => c.Timeout = TimeSpan.FromSeconds(60));
builder.Services.AddHostedService<AppSyncWorker>();

// Behind Cloudflare and Azure: trust the forwarded scheme and client address.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

var app = builder.Build();

app.UseForwardedHeaders();

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapAdditionalIdentityEndpoints();

await DbSeeder.SeedAsync(app.Services);

app.Run();
