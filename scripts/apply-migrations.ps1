<#
.SYNOPSIS
    Applies every module's EF Core migrations against one target database.

.DESCRIPTION
    ERP Factory is a modular monolith: every module owns its own DbContext, migration history
    table (in its own SQL schema), and IDesignTimeDbContextFactory - but at runtime they all
    share the single "ERP" database configured on ERP.WebHost. There is no automatic
    "migrate on startup" step (deliberately - auto-migrating on every process start is not safe
    for a multi-instance production deployment), so migrations must be applied explicitly, once
    per module, before the Host is started against a fresh or upgraded database.

    This script walks scripts/Modules.txt (one Infrastructure .csproj per module) and runs
    `dotnet ef database update` for each, overriding the design-time factory's placeholder
    connection string with the real target via --connection.

.PARAMETER ConnectionString
    Full SQL Server connection string to migrate. Defaults to the local docker-compose target
    (localhost,1433 / database ERP) using SQL_SA_PASSWORD from .env.

.EXAMPLE
    ./scripts/apply-migrations.ps1
    ./scripts/apply-migrations.ps1 -ConnectionString "Server=prod-sql;Database=ERP;User Id=erp_app;Password=***;TrustServerCertificate=True;"
#>
[CmdletBinding()]
param(
    [string]$ConnectionString
)

$ErrorActionPreference = "Stop"
$repoRoot = Split-Path -Parent $PSScriptRoot

if (-not $ConnectionString) {
    $envFile = Join-Path $repoRoot ".env"
    if (-not (Test-Path $envFile)) {
        throw "No -ConnectionString given and no .env found at $envFile. Run scripts/deploy.ps1 first, or pass -ConnectionString explicitly."
    }
    $sqlPassword = (Get-Content $envFile | Where-Object { $_ -match '^SQL_SA_PASSWORD=' }) -replace '^SQL_SA_PASSWORD=', ''
    if (-not $sqlPassword) {
        throw "SQL_SA_PASSWORD not set in $envFile."
    }
    $ConnectionString = "Server=localhost,1433;Database=ERP;User Id=sa;Password=$sqlPassword;TrustServerCertificate=True;"
}

$moduleListFile = Join-Path $PSScriptRoot "Modules.txt"
$modules = Get-Content $moduleListFile | Where-Object { $_.Trim() -ne "" }

Write-Host "Applying migrations for $($modules.Count) modules against target database..." -ForegroundColor Cyan

$failed = @()
foreach ($relativeProject in $modules) {
    $project = Join-Path $repoRoot $relativeProject
    $moduleName = (Get-Item $project).BaseName -replace '^ERP\.Modules\.', '' -replace '\.Infrastructure$', ''
    Write-Host "`n==> [$moduleName] dotnet ef database update" -ForegroundColor Yellow

    & dotnet ef database update `
        --project $project `
        --connection $ConnectionString `
        --no-build:$false

    if ($LASTEXITCODE -ne 0) {
        Write-Host "==> [$moduleName] FAILED" -ForegroundColor Red
        $failed += $moduleName
    } else {
        Write-Host "==> [$moduleName] OK" -ForegroundColor Green
    }
}

Write-Host ""
if ($failed.Count -gt 0) {
    Write-Host "Migration failed for: $($failed -join ', ')" -ForegroundColor Red
    exit 1
}

Write-Host "All module migrations applied successfully." -ForegroundColor Green
