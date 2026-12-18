#!/usr/bin/env bash
# One-time Azure infrastructure setup for Foundry.
# Run with: az login, then set the required env vars below and execute this script.
set -euo pipefail

RESOURCE_GROUP="foundry-rg"
LOCATION="japaneast"
APP_NAME="foundry-api-coderold"
DB_SERVER_NAME="foundry-db-coderold"
DB_NAME="foundry"
DB_ADMIN_USER="foundryadmin"
DB_ADMIN_PASSWORD="${DB_ADMIN_PASSWORD:?DB_ADMIN_PASSWORD env var is required}"
JWT_SECRET="${JWT_SECRET:?JWT_SECRET env var is required}"
GITHUB_CLIENT_ID="${GITHUB_CLIENT_ID:?GITHUB_CLIENT_ID env var is required}"
GITHUB_CLIENT_SECRET="${GITHUB_CLIENT_SECRET:?GITHUB_CLIENT_SECRET env var is required}"
GITHUB_REPO="${GITHUB_REPO:?GITHUB_REPO env var is required (e.g. coderold/Foundry)}"

echo "Creating resource group..."
az group create --name "$RESOURCE_GROUP" --location "$LOCATION"

echo "Creating PostgreSQL Flexible Server..."
az postgres flexible-server create \
  --resource-group "$RESOURCE_GROUP" \
  --name "$DB_SERVER_NAME" \
  --location "$LOCATION" \
  --admin-user "$DB_ADMIN_USER" \
  --admin-password "$DB_ADMIN_PASSWORD" \
  --sku-name Standard_B1ms \
  --tier Burstable \
  --storage-size 32 \
  --version 16 \
  --public-access none \
  --yes

az postgres flexible-server db create \
  --resource-group "$RESOURCE_GROUP" \
  --server-name "$DB_SERVER_NAME" \
  --name "$DB_NAME"

az postgres flexible-server firewall-rule create \
  --resource-group "$RESOURCE_GROUP" \
  --name "$DB_SERVER_NAME" \
  --rule-name AllowAzureServices \
  --start-ip-address 0.0.0.0 \
  --end-ip-address 0.0.0.0

DB_HOST="${DB_SERVER_NAME}.postgres.database.azure.com"
CONNECTION_STRING="Host=${DB_HOST};Port=5432;Database=${DB_NAME};Username=${DB_ADMIN_USER};Password=${DB_ADMIN_PASSWORD};SSL Mode=Require"

echo "Creating App Service plan..."
az appservice plan create \
  --resource-group "$RESOURCE_GROUP" \
  --name "${APP_NAME}-plan" \
  --is-linux \
  --sku B1

echo "Creating Web App..."
az webapp create \
  --resource-group "$RESOURCE_GROUP" \
  --plan "${APP_NAME}-plan" \
  --name "$APP_NAME" \
  --container-image-name "ghcr.io/${GITHUB_REPO,,}/foundry-api:latest"

echo "Configuring app settings..."
az webapp config appsettings set \
  --resource-group "$RESOURCE_GROUP" \
  --name "$APP_NAME" \
  --settings \
    ASPNETCORE_ENVIRONMENT=Production \
    "ConnectionStrings__Default=${CONNECTION_STRING}" \
    "Jwt__Secret=${JWT_SECRET}" \
    Jwt__Issuer=foundry-api \
    Jwt__Audience=foundry-extension \
    "GitHub__ClientId=${GITHUB_CLIENT_ID}" \
    "GitHub__ClientSecret=${GITHUB_CLIENT_SECRET}"

echo "Creating service principal for GitHub Actions..."
SUBSCRIPTION_ID=$(az account show --query id -o tsv)

SP=$(az ad sp create-for-rbac \
  --name "foundry-github-actions" \
  --role contributor \
  --scopes "/subscriptions/${SUBSCRIPTION_ID}/resourceGroups/${RESOURCE_GROUP}" \
  --json-auth)

CLIENT_ID=$(echo "$SP" | jq -r .clientId)
TENANT_ID=$(echo "$SP" | jq -r .tenantId)

az ad app federated-credential create \
  --id "$CLIENT_ID" \
  --parameters "{
    \"name\": \"foundry-main\",
    \"issuer\": \"https://token.actions.githubusercontent.com\",
    \"subject\": \"repo:${GITHUB_REPO}:ref:refs/heads/main\",
    \"audiences\": [\"api://AzureADTokenExchange\"]
  }"

echo ""
echo "Add these as GitHub Actions secrets:"
echo "  AZURE_CLIENT_ID       = ${CLIENT_ID}"
echo "  AZURE_TENANT_ID       = ${TENANT_ID}"
echo "  AZURE_SUBSCRIPTION_ID = ${SUBSCRIPTION_ID}"
echo ""
echo "Add this as a GitHub Actions variable:"
echo "  AZURE_WEBAPP_NAME     = ${APP_NAME}"
