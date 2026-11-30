<#
.SYNOPSIS
    Scaffolds the live database into .\scaffold-reference as a read-only reference.

.DESCRIPTION
    The scaffold is used only to check the hand-written entity configurations (every "// VERIFY" comment in
    src\Durablast.Erp.Data\Configurations). It isn't compiled into any project and isn't committed
    (.gitignore excludes scaffold-reference\). It only reads the schema; nothing in the database changes.

.EXAMPLE
    .\tools\Scaffold-Reference.ps1 -Server "SQLSRV\SQLEXPRESS" -Database "pbERP"
#>
param(
    [Parameter(Mandatory)] [string] $Server,
    [Parameter(Mandatory)] [string] $Database
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$dataProject = Join-Path $root 'src\Durablast.Erp.Data\Durablast.Erp.Data.csproj'
$output = Join-Path $root 'scaffold-reference'

# Make sure the dotnet-ef tool is available.
dotnet ef --version *> $null
if ($LASTEXITCODE -ne 0) {
    Write-Host 'Installing the dotnet-ef tool...'
    dotnet tool install --global dotnet-ef
}

$connection = "Server=$Server;Database=$Database;Trusted_Connection=True;TrustServerCertificate=True"

dotnet ef dbcontext scaffold $connection Microsoft.EntityFrameworkCore.SqlServer `
    --project $dataProject `
    --startup-project $dataProject `
    --output-dir $output `
    --context-dir $output `
    --context ScaffoldReferenceContext `
    --namespace Durablast.Erp.ScaffoldReference `
    --use-database-names `
    --no-pluralize `
    --no-onconfiguring `
    --force

if ($LASTEXITCODE -ne 0) { throw 'Scaffold failed. Check the server and database names and that you can connect with Windows authentication.' }

Write-Host ''
Write-Host "Scaffold written to $output"
Write-Host 'Next: compare ScaffoldReferenceContext.cs (column names, types, lengths, nullability, defaults, indexes)'
Write-Host 'with src\Durablast.Erp.Data\Configurations, and run database\checks\SchemaSnapshot.sql on the live DB.'
