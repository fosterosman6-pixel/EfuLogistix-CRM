# EfuLogistix and Technologies CRM

The back office for growing the business: vehicle owner and driver recruitment, business clients,
marketing (SMS campaigns, rank visits) and funders, with roles and feature-by-feature access set by the admin.
Finance, Projects, Office staff and Assets come next (their access switches already exist).

**Stack:** C# · .NET 10 · Blazor (interactive server) · MudBlazor · Entity Framework Core · PostgreSQL (CRM tables in the `crm` schema) ·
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
| Finance (income, expenses, invoices, tax) | `/finance` | `finance.money`, `finance.invoices` (+ Approve), `finance.tax` |
| Projects (tech branch: quote, tasks, hours, invoice) | `/projects` | `projects.work` |
| Office staff (staff, leave, payroll) | `/staff` | `staff.ownleave` (own record), `staff.payroll` (everyone) |
| Assets (what we own, who has it) | `/assets` | `assets.own` (View: own items; Add & edit: all) |
| Apps (EfuLogistix, EfuChat) | `/apps` | `apps.health` |
| Roles & access (admin) | `/admin/roles` | `admin.roles` (Add & edit) |

Access levels: **No access → View → Add & edit → Delete**, plus **Approve** where it applies.
A switched-off feature disappears from that person's menu. Extra access for one person adds to their role.

## Run on your computer

```bash
cd src/EfuCrm
# The database tables come from the committed migrations; the app applies them when it starts.
dotnet user-secrets set "Seed:AdminEmail" "you@example.com"
dotnet user-secrets set "Seed:AdminPassword" "<a strong password>"
dotnet run
```

Development adds sample data. Point `ConnectionStrings:DefaultConnection` at any PostgreSQL
database (for example `Host=localhost;Database=efucrm;Username=postgres;Password=...`).

## Deploy to Azure

Before every deployment, go through [DEPLOY_CHECKLIST.md](DEPLOY_CHECKLIST.md) (the 10-step pre-deploy check).

**Quick way:** open [Azure Cloud Shell](https://shell.azure.com) (Bash) and run
`curl -fsSL https://raw.githubusercontent.com/fosterosman6-pixel/EfuLogistix-CRM/crm-first-version/scripts/azure-setup.sh -o azure-setup.sh && bash azure-setup.sh`.
It does steps 1 and 2 below (and turns on logs); you type the admin password, the database password is generated and never shown.
The steps by hand:

1. **Database (moved to PostgreSQL in Dec 2026; the old Azure SQL steps are kept for history):** create a SQL server + database (Basic or S0 is enough to start). In its firewall, allow only the web app's outbound addresses (`possibleOutboundIpAddresses`), not "Allow Azure services"; `scripts/azure-setup.sh` does this.
2. **App Service:** Linux, .NET 10, name `efulogistix-crm` (or change `APP_NAME` in the workflow).
   - Configuration → General settings: **Web sockets On**, **ARR affinity On**, Always on On.
   - Configuration → Connection strings: `DefaultConnection` (type SQLAzure) = the database connection string.
   - Configuration → Application settings: `Seed__AdminEmail`, `Seed__AdminPassword`, `Seed__AdminName`.
     The first admin is created on first start; then remove the password setting.
3. **GitHub:** nothing to store. Deploys sign in to Azure with a short-lived federated token (Azure app `efulogistix-crm-deploy`, allowed to deploy to this web app only; basic publishing is switched off).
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

## Connect the apps (EfuLogistix and EfuChat)

The back office reads each app once an hour. It only reads: if it is down, bookings and chats keep working.
Each app gets one small, key-protected endpoint (files in `integrations/`):

**EfuLogistix (Supabase)**
1. Already in the EfuLogistix repo as `supabase/schema_v206_erp_summary.sql` (branch erp-read-endpoints),
   test it with `test_erp_summary.sql` on a scratch database, then run it in the Supabase SQL editor.
   Then run `schema_v207_erp_people_pages.sql` too: the back office reads people in pages of 1,000 and sees message-consent changes.
2. Pick a long random key and store its hash (the `insert into public.erp_access ...` line at the top of the file).
3. In Azure App Service → Environment variables:
   `Apps__EfuLogistix__SummaryUrl` = `https://<project>.supabase.co/rest/v1/rpc/erp_summary`,
   `Apps__EfuLogistix__PeopleUrl` = `https://<project>.supabase.co/rest/v1/rpc/erp_people`,
   `Apps__EfuLogistix__ApiKey` = the project's public anon key, `Apps__EfuLogistix__ErpKey` = the key from step 2.

**EfuChat (Firebase)**
1. Already in EfuChat as `functions/src/erp.ts` (branch erp-read-endpoints), exported with
   `export { erpSummary, erpPeople } from './erp.js';` to `functions/src/index.ts`.
2. `firebase functions:secrets:set ERP_READ_KEY` (a different long random key), then deploy the functions.
3. In Azure: `Apps__EfuChat__SummaryUrl` and `Apps__EfuChat__PeopleUrl` = the two function URLs,
   `Apps__EfuChat__ErpKey` = the key from step 2.
4. EfuChat needs a "Messages from EfuLogistix and Technologies" switch saved as `settings.companyMessages`, with the time of the change in `settings.companyMessagesAt`
   in `users/{uid}/private/account`; until then its opt-in count stays 0.

People are matched to CRM contacts by phone number (local form, e.g. 0991234567).

## Not done yet

- The first database migration is created automatically by GitHub Actions on the next push (if missing).
- SMS sending through Airtel/TNM: approved campaigns wait as *Scheduled*.
- Passenger SMS list comes from the fleet app.
- Sending EfuChat campaign messages (needs a send endpoint in EfuChat).
- Finance by product (comes with the Finance screens).
- ERP screens (Finance, Projects, Office staff, Assets).
