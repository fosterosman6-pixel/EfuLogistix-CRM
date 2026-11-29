# Pre-deploy check (every deployment)

The owner's 10-step check. Go through it in order before every deployment of the CRM/back office,
and the same steps for EfuLogistix and EfuChat. Do not deploy with a step marked ✗.

| # | Step | What "go" means here | First deployment |
|---|---|---|---|
| 01 | **Env vars** | Database connection string and API keys live in Azure App Service settings, never in code. | ✓ Code has only an empty/local placeholder. To do in Azure: `DefaultConnection`, `Seed__*`, `Apps__*`. |
| 02 | **Secrets** | No passwords, keys or tokens in the repo or in chat. Secret keys set by the owner only. | ✓ Repo scanned: none found. ✗ Repo is **public**: make it private. |
| 03 | **Debug mode** | `ASPNETCORE_ENVIRONMENT` is `Production` (the default on App Service). No sample data, no developer error pages. | ✓ Sample data and developer pages are only on in Development. Check Azure does not set `Development`. |
| 04 | **Migrations** | Every model change has a committed migration (CI adds one if missing); the app applies them on start. Back up first. | ✓ `Initial` and `Update…` committed. |
| 05 | **Security** | No public sign-up; roles and access set; lockout on; admin password removed from settings after first sign-in. | ✓ In code. After first sign-in: delete `Seed__AdminPassword`. Optional: Cloudflare Access for staff only. |
| 06 | **Validation** | Every save checks access on the server, not only in the menu; required fields checked. | ✓ Pages and saves check the person's access level. Form checks are basic (required fields). |
| 07 | **HTTPS** | HTTPS only (redirect + HSTS); Cloudflare SSL **Full (strict)** with an origin certificate. | ✓ In code. To do: Cloudflare setup (README). |
| 08 | **Logging** | App Service logs on (or Application Insights); app errors visible to the owner. | ✗ Turn on App Service logging (Monitoring → App Service logs) or Application Insights. |
| 09 | **Monitoring** | An uptime check on the live address and an alert when it is down or slow; Apps page shows if the app reads fail. | ✗ Add an uptime check (like EfuLogistix `uptime.yml`) and an Azure alert. |
| 10 | **Rollback** | Know how to go back: redeploy the last good commit. If the branch has moved on, make a branch at that commit (GitHub → commit → Browse files → branch menu, type a name like `rollback-<date>`, Create branch), then Actions → Build and deploy → Run workflow, choose that branch and tick **Deploy**; Azure SQL point-in-time restore for the database. Migrations only move forward, so restore the database if a migration must be undone. | ✓ Possible today. Note the last good commit before each deploy. |

Record each deployment's result in the pull request or commit message: the 10 steps and ✓/✗.
