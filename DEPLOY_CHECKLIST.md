# Pre-deploy check (every deployment)

The owner's 10-step check. Go through it in order before every deployment of the CRM/back office,
and the same steps for EfuLogistix and EfuChat. Do not deploy with a step marked ✗.

| # | Step | What "go" means here | First deployment |
|---|---|---|---|
| 01 | **Env vars** | Database connection string and API keys live in Azure App Service settings, never in code. | ✓ Connection string and seed settings in App Service settings; none in code. |
| 02 | **Secrets** | No passwords, keys or tokens in the repo or in chat. Secret keys set by the owner only. | ✓ Database password generated in Azure, never shown; deploys use federated sign-in (no secret in GitHub); admin password setting removed after first sign-in. ✗ Repo is **public**: make it private. |
| 03 | **Debug mode** | `ASPNETCORE_ENVIRONMENT` is `Production` (the default on App Service). No sample data, no developer error pages. | ✓ `ASPNETCORE_ENVIRONMENT=Production`, sample data off. |
| 04 | **Migrations** | Every model change has a committed migration (CI adds one if missing); the app applies them on start. Back up first. | ✓ Committed migrations (CI adds missing ones); applied on start. |
| 05 | **Security** | No public sign-up; roles and access set; lockout on; admin password removed from settings after first sign-in. | ✓ No public sign-up, lockout on, basic publishing off, deploy identity limited to the web app, database firewall open only to the web app's own outbound addresses (no 0.0.0.0 rule); EfuLogistix link uses a key whose hash only is stored in EfuLogistix. Optional: Cloudflare Access. |
| 06 | **Validation** | Every save checks access on the server, not only in the menu; required fields checked. | ✓ Pages and saves check the person's access level. Form checks are basic (required fields). |
| 07 | **HTTPS** | HTTPS only (redirect + HSTS); Cloudflare SSL **Full (strict)** with an origin certificate. | ✓ HTTPS only, TLS 1.2+, FTP off. To do: Cloudflare in front (README). |
| 08 | **Logging** | App Service logs on (or Application Insights); app errors visible to the owner. | ✓ App and web-server logs on (App Service logs). |
| 09 | **Monitoring** | An uptime check on the live address and an alert when it is down or slow; Apps page shows if the app reads fail. | ✓ `uptime.yml` checks the sign-in page every 15 minutes; GitHub emails on failure. |
| 10 | **Rollback** | Know how to go back: redeploy the last good commit. If the branch has moved on, make a branch at that commit (GitHub → commit → Browse files → branch menu, type a name like `rollback-<date>`, Create branch), then Actions → Build and deploy → Run workflow, choose that branch and tick **Deploy**; For the database, keep a `pg_dump` of the `crm` schema before any migration and restore it if needed. Migrations only move forward, so restore the database if a migration must be undone. | ✓ Redeploy an older commit with `[deploy]` or Run workflow; take a `pg_dump` of the `crm` schema before migrations. |

Record each deployment's result in the pull request or commit message: the 10 steps and ✓/✗.
