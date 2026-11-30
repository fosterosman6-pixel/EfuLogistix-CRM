# EfuLogistix CRM and ERP: rules for every session

Read this first. Keep it updated when something changes.

## What this is
The CRM (and later ERP) for EfuLogistix and Technologies, for growing the business, not running trips: vehicle owner recruitment, business clients (parcels, car hire, monthly accounts, tech-branch clients), funders and programs. Stack: Blazor + MudBlazor (C#), Azure SQL, Azure App Service, Cloudflare in front (domain, SSL, protection). Azure only. Later the ERP wires EfuChat and EfuLogistix together. The admin assigns each staff member access to specific features (for example a marketing and recruiting officer role).

## Status
Only the README exists. No code yet. Screen mockups are drawn first (in a separate chat) and approved before building.

## Rules (from the owner)
- New screens or layout changes: send drawn mockups (pictures) first, build after approval.
- Compile-check first (`dotnet build`); publish or deploy only when told. Batch changes; use `[skip ci]` on commits.
- Never enter passwords or keys for the owner; the owner types secrets. Keep secrets in App Service settings, never in code.
- Do not name technology providers in public text.
- Access control is enforced on the server (policies per role and feature), not only by hiding menu items.
- Every amount shows its own currency; never add different currencies together.
- Before any deployment or change, follow `docs/DEPLOY_CHECKLIST.md`.

## Accessibility rules (from the UI audit, 30 Nov 2026)
- Every icon-only button has a tooltip or `aria-label` (MudBlazor `MudIconButton` needs `aria-label`).
- CSS honours `prefers-reduced-motion`; tap areas are at least 44px on touch screens; text is never below 13px.

## Done means
1. `dotnet build` passes with no errors and tests pass.
2. Any database change is applied, then confirmed by querying, and its test passes.
3. The final message says what was checked and what was not.

## Keep this file current
Update this file in the same commit whenever a folder, rule, test or known problem changes.
