#!/usr/bin/env bash
set -euo pipefail

# One-time bootstrap of the first ADMIN account.
# Usage:
#   ConnectionStrings__DefaultConnection="Host=...;Database=...;Username=...;Password=..." \
#     ./scripts/bootstrap-admin.sh <existing-user-guid>

if [[ $# -ne 1 ]]; then
  echo "Usage: $0 <existing-user-guid>" >&2
  exit 2
fi

CONFIRM_BOOTSTRAP=1 dotnet run \
  --project tools/BootstrapAdmin/BootstrapAdmin.csproj \
  --no-launch-profile \
  -- "$1"
