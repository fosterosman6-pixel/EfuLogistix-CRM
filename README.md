# EfuLogistix and Technologies CRM

The back office for growing the business: vehicle owner and driver recruitment, business clients,
marketing (SMS campaigns, rank visits) and funders, with roles and feature-by-feature access set by the admin.
Finance, Projects, Office staff and Assets come next (their access switches already exist).

**Stack:** C# · .NET 8 · Blazor (interactive server) · MudBlazor · Entity Framework Core · Azure SQL ·
Azure App Service · Cloudflare in front (domain, SSL, protection). Installable on phones and Windows (PWA).

## Screens

| Menu | Page | Access key |
|---|---|---|
| Dashboard | `/` | `crm.dashboard` |
| Contacts & companies | `/contacts`, `/contacts/{id}` | `crm.contacts` |
| Owner recruitment (Overview + Board) | `/owners` | `crm.owners` |
| Driver recruitment (Overview + Board) | `/drivers` | `crm.drivers` |
| Business clients | `/clients` | `crm.clients` |
| Marketing | `/marketing` | `crm.marketing` (+ Approve) |
| Funders & programs | `/funders` | `crm.funders` |
| Roles & access (admin) | `/admin/roles` | `admin.roles` (Add & edit) |

Access levels: **No access → View → Add & edit → Delete**, plus **Approve** where it applies.
A switched-off feature disappears from that person's menu. Extra access for one person adds to their role.

## Run on your computer

```bash
dotnet tool install --global dotnet-ef        # once
cd src/EfuCrm
dotnet ef migrations add Initial -o Data/Migrations   # once, creates the database tables
dotnet user-secrets set "Seed:AdminEmail" "you@example.com"
dotnet user-secrets set "Seed:AdminPassword" "<a strong password>"
dotnet run
```

Development uses SQL Server LocalDB (Windows) and adds sample data. On Mac/Linux, point
`ConnectionStrings:DefaultConnection` at any SQL Server (for example the Azure SQL database).

## Deploy to Azure

1. **Azure SQL:** create a SQL server + database (Basic or S0 is enough to start). Allow Azure services in its firewall.
2. **App Service:** Linux, .NET 8, name `efulogistix-crm` (or change `APP_NAME` in the workflow).
   - Configuration → General settings: **Web sockets On**, **ARR affinity On**, Always on On.
   - Configuration → Connection strings: `DefaultConnection` (type SQLAzure) = the database connection string.
   - Configuration → Application settings: `Seed__AdminEmail`, `Seed__AdminPassword`, `Seed__AdminName`.
     The first admin is created on first start; then remove the password setting.
3. **GitHub:** add the App Service publish profile as secret `AZURE_WEBAPP_PUBLISH_PROFILE`.
   Every push is compile-checked. To deploy: Actions → *Build and deploy* → Run workflow → tick *Deploy*.

## Cloudflare in front

1. Buy or move the domain to Cloudflare (e.g. `efulogistix.com`).
2. In Azure App Service → Custom domains → add `crm.efulogistix.com`. Azure shows a TXT record
   (`asuid.crm`) and a CNAME (`crm` → `efulogistix-crm.azurewebsites.net`). Add both in Cloudflare DNS.
3. Certificate: create a **Cloudflare Origin Certificate** (SSL/TLS → Origin Server), upload it to App Service
   (Certificates → Bring your own), and bind it to the custom domain. Then set Cloudflare SSL/TLS mode to **Full (strict)**.
4. Turn the CNAME's proxy **on** (orange cloud). Network → **WebSockets on** (the live screens need it).
5. Optional: Security → WAF rules, and Zero Trust → Access to allow only staff emails before the sign-in page.

The app trusts forwarded headers, so sign-in and HTTPS work behind Cloudflare and Azure.

## Not done yet

- The first database migration is created automatically by GitHub Actions on the next push (if missing).
- SMS sending through Airtel/TNM: approved campaigns wait as *Scheduled*.
- Passenger SMS list comes from the fleet app.
- ERP screens (Finance, Projects, Office staff, Assets).
