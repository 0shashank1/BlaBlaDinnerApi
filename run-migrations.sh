
#!/usr/bin/env bash

set -Eeuo pipefail

# Project paths
ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

INFRA_PROJECT="$ROOT_DIR/Src/BlaBlaDinner.Infrastructure/BlaBlaDinner.Infrastructure.csproj"
API_PROJECT="$ROOT_DIR/Src/BlaBlaDinner.Api/BlaBlaDinner.Api.csproj"

MIGRATION_NAME="${1:-InitialCreate}"

echo "======================================"
echo " BlaBlaDinner - EF Core Migrations"
echo "======================================"

# Validate projects
if [[ ! -f "$INFRA_PROJECT" || ! -f "$API_PROJECT" ]]; then
    echo "ERROR: Project files not found."
    exit 1
fi

# Check .NET SDK
if ! command -v dotnet &>/dev/null; then
    echo "ERROR: .NET SDK is not installed."
    exit 1
fi

echo "Checking EF Core tools..."

# Install EF tools if missing
if ! dotnet tool list --global | grep -q "dotnet-ef"; then
    dotnet tool install --global dotnet-ef --version 10.0.0
fi

export PATH="$PATH:$HOME/.dotnet/tools"

echo "Restoring dependencies..."
dotnet restore "$API_PROJECT"

echo "Building solution..."
dotnet build "$API_PROJECT"

echo "Creating migration: $MIGRATION_NAME"

dotnet ef migrations add "$MIGRATION_NAME" \
    --project "$INFRA_PROJECT" \
    --startup-project "$API_PROJECT" \
    --output-dir Persistence/Migrations

echo "Applying migrations to database..."

dotnet ef database update \
    --project "$INFRA_PROJECT" \
    --startup-project "$API_PROJECT"

echo "======================================"
echo " Migrations completed successfully!"
echo "======================================"
