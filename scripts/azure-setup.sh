#!/usr/bin/env bash
# One-time Azure setup for the EfuLogistix and Technologies CRM.
# Run it in Azure Cloud Shell (https://shell.azure.com, choose Bash):
#   curl -fsSL https://raw.githubusercontent.com/fosterosman6-pixel/EfuLogistix-CRM/crm-first-version/scripts/azure-setup.sh -o azure-setup.sh && bash azure-setup.sh
#
# It creates: a resource group, an Azure SQL server + database, a Linux App Service (.NET 10),
# and sets the app up per the 10-step pre-deploy check (DEPLOY_CHECKLIST.md):
#   01/02 the database connection and the first-admin password go into App Service settings, never into code;
#         the database password is generated here and never shown
#   03 Production mode   04 migrations run when the app starts   05/07 HTTPS only, TLS 1.2+, FTP off
#   08 app and web-server logs on   10 nothing is deleted; run it again safely (it skips what exists)
# Safe to run again: existing resources are kept.
set -euo pipefail

LOCATION="${LOCATION:-southafricanorth}"   # nearest Azure region to Malawi
RG="${RG:-efulogistix-crm-rg}"
APP="${APP:-efulogistix-crm}"              # must match APP_NAME in .github/workflows/azure-app-service.yml
PLAN="${PLAN:-efulogistix-crm-plan}"
DB="${DB:-efucrm}"
SQL="${SQL:-efulogistix-crm-sql}"          # server names are worldwide; a short code is added if taken

say() { printf '\n\033[1;32m== %s\033[0m\n' "$*"; }

say "Subscription"
az account show --query "{name:name, id:id}" -o table

read -rp "First admin email (your CRM sign-in): " ADMIN_EMAIL
read -rp "First admin full name: " ADMIN_NAME
while true; do
  read -rsp "First admin password (10+ characters, typed hidden): " ADMIN_PW; echo
  read -rsp "Type it again: " ADMIN_PW2; echo
  [[ "$ADMIN_PW" == "$ADMIN_PW2" && ${#ADMIN_PW} -ge 10 ]] && break
  echo "They don't match or are shorter than 10 characters. Try again."
done

say "Resource group $RG in $LOCATION"
az group create -n "$RG" -l "$LOCATION" -o none

say "Azure SQL server"
EXISTING_SQL=$(az sql server list -g "$RG" --query "[0].name" -o tsv)
SQL_ADMIN="efucrmadmin"
SQL_PW="$(openssl rand -base64 30 | tr -dc 'A-Za-z0-9' | head -c 28)Aa1!"
if [[ -n "$EXISTING_SQL" ]]; then
  SQL="$EXISTING_SQL"
  echo "Using existing server $SQL; resetting its admin password to a new generated one."
  az sql server update -g "$RG" -n "$SQL" --admin-password "$SQL_PW" -o none
else
  if ! az sql server create -g "$RG" -n "$SQL" -l "$LOCATION" --admin-user "$SQL_ADMIN" --admin-password "$SQL_PW" -o none 2>/dev/null; then
    SQL="$SQL-$(openssl rand -hex 3)"
    az sql server create -g "$RG" -n "$SQL" -l "$LOCATION" --admin-user "$SQL_ADMIN" --admin-password "$SQL_PW" -o none
  fi
fi
SQL_ADMIN=$(az sql server show -g "$RG" -n "$SQL" --query administratorLogin -o tsv)
# Only Azure services (the App Service) may connect; no public addresses.
az sql server firewall-rule create -g "$RG" -s "$SQL" -n AllowAzureServices \
  --start-ip-address 0.0.0.0 --end-ip-address 0.0.0.0 -o none 2>/dev/null || true
az sql server update -g "$RG" -n "$SQL" --minimal-tls-version 1.2 -o none

say "Database $DB"
if ! az sql db show -g "$RG" -s "$SQL" -n "$DB" -o none 2>/dev/null; then
  # Serverless with the free monthly allowance; pauses when idle. Falls back to Basic if the free offer is used up.
  az sql db create -g "$RG" -s "$SQL" -n "$DB" -e GeneralPurpose -f Gen5 -c 1 --compute-model Serverless \
      --use-free-limit --free-limit-exhaustion-behavior AutoPause --auto-pause-delay 60 \
      --backup-storage-redundancy Local -o none \
    || az sql db create -g "$RG" -s "$SQL" -n "$DB" --service-objective Basic --backup-storage-redundancy Local -o none
fi
CONN="Server=tcp:$SQL.database.windows.net,1433;Initial Catalog=$DB;User ID=$SQL_ADMIN;Password=$SQL_PW;Encrypt=True;TrustServerCertificate=False;Connection Timeout=60;"

say "App Service plan and app $APP"
az appservice plan create -g "$RG" -n "$PLAN" -l "$LOCATION" --is-linux --sku B1 -o none
if ! az webapp show -g "$RG" -n "$APP" -o none 2>/dev/null; then
  az webapp create -g "$RG" -p "$PLAN" -n "$APP" --runtime "DOTNETCORE:10.0" -o none \
    || { echo "The name $APP is taken worldwide. Run again with APP=<another-name>, and change APP_NAME in the workflow to match."; exit 1; }
fi

say "Security and connection settings"
az webapp update -g "$RG" -n "$APP" --https-only true --client-affinity-enabled true -o none
az webapp config set -g "$RG" -n "$APP" --web-sockets-enabled true --always-on true \
  --min-tls-version 1.2 --ftps-state Disabled --http20-enabled true -o none
az webapp config connection-string set -g "$RG" -n "$APP" -t SQLAzure \
  --settings DefaultConnection="$CONN" -o none
az webapp config appsettings set -g "$RG" -n "$APP" -o none --settings \
  ASPNETCORE_ENVIRONMENT=Production \
  Seed__AdminEmail="$ADMIN_EMAIL" Seed__AdminName="$ADMIN_NAME" Seed__AdminPassword="$ADMIN_PW" \
  Seed__SampleData=false
unset ADMIN_PW ADMIN_PW2 SQL_PW CONN

say "Logging"
az webapp log config -g "$RG" -n "$APP" --application-logging filesystem --level warning \
  --web-server-logging filesystem --detailed-error-messages false --failed-request-tracing false -o none

say "Publish profile for GitHub (deploys run from GitHub Actions)"
# New apps have basic publishing switched off; the publish profile needs it for GitHub deploys only.
az resource update -g "$RG" --namespace Microsoft.Web --resource-type basicPublishingCredentialsPolicies \
  --parent "sites/$APP" -n scm --set properties.allow=true -o none
az webapp deployment list-publishing-profiles -g "$RG" -n "$APP" --xml > "$HOME/efucrm-publish-profile.xml"
chmod 600 "$HOME/efucrm-publish-profile.xml"

cat <<EOF

Done. Next:
 1. Show the publish profile:   cat ~/efucrm-publish-profile.xml
    Copy all of it into GitHub: EfuLogistix-CRM → Settings → Secrets and variables → Actions →
    New repository secret, name AZURE_WEBAPP_PUBLISH_PROFILE. Then delete the file:  rm ~/efucrm-publish-profile.xml
 2. Deploy: GitHub → Actions → Build and deploy → Run workflow → tick Deploy.
 3. Open https://$APP.azurewebsites.net and sign in as $ADMIN_EMAIL.
 4. After the first sign-in, remove the password setting:
      az webapp config appsettings delete -g $RG -n $APP --setting-names Seed__AdminPassword
EOF
