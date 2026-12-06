#!/usr/bin/env bash
# Applies every module's EF Core migrations against one target database.
#
# ERP Factory is a modular monolith: every module owns its own DbContext, migration history
# table (in its own SQL schema), and IDesignTimeDbContextFactory - but at runtime they all share
# the single "ERP" database configured on ERP.WebHost. There is no automatic "migrate on
# startup" step (auto-migrating on every process start is not safe for a multi-instance
# production deployment), so migrations must be applied explicitly, once per module, before the
# Host is started against a fresh or upgraded database.
#
# Usage:
#   ./scripts/apply-migrations.sh
#   ./scripts/apply-migrations.sh "Server=prod-sql;Database=ERP;User Id=erp_app;Password=***;TrustServerCertificate=True;"

set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"

CONNECTION_STRING="${1:-}"

if [[ -z "$CONNECTION_STRING" ]]; then
    ENV_FILE="$REPO_ROOT/.env"
    if [[ ! -f "$ENV_FILE" ]]; then
        echo "No connection string given and no .env found at $ENV_FILE. Run scripts/deploy.sh first, or pass a connection string as \$1." >&2
        exit 1
    fi
    SQL_PASSWORD="$(grep '^SQL_SA_PASSWORD=' "$ENV_FILE" | cut -d= -f2-)"
    if [[ -z "$SQL_PASSWORD" ]]; then
        echo "SQL_SA_PASSWORD not set in $ENV_FILE." >&2
        exit 1
    fi
    CONNECTION_STRING="Server=localhost,1433;Database=ERP;User Id=sa;Password=$SQL_PASSWORD;TrustServerCertificate=True;"
fi

MODULE_LIST_FILE="$SCRIPT_DIR/Modules.txt"
FAILED=()

echo "Applying migrations for $(grep -c . "$MODULE_LIST_FILE") modules against target database..."

while IFS= read -r relative_project; do
    [[ -z "$relative_project" ]] && continue
    project="$REPO_ROOT/$relative_project"
    module_name="$(basename "$project" .csproj)"
    module_name="${module_name#ERP.Modules.}"
    module_name="${module_name%.Infrastructure}"

    echo ""
    echo "==> [$module_name] dotnet ef database update"
    if dotnet ef database update --project "$project" --connection "$CONNECTION_STRING"; then
        echo "==> [$module_name] OK"
    else
        echo "==> [$module_name] FAILED"
        FAILED+=("$module_name")
    fi
done < <(tr -d '\r' < "$MODULE_LIST_FILE")

echo ""
if [[ ${#FAILED[@]} -gt 0 ]]; then
    echo "Migration failed for: ${FAILED[*]}" >&2
    exit 1
fi

echo "All module migrations applied successfully."
