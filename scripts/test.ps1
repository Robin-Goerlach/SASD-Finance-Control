[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Debug'
)

$ErrorActionPreference = 'Stop'
$repositoryRoot = Split-Path -Parent $PSScriptRoot
$solution = Join-Path $repositoryRoot 'Sasd.FinanceControl.sln'

Write-Host "Restoring $solution ..."
dotnet restore $solution

Write-Host "Building $solution ($Configuration) ..."
dotnet build $solution --configuration $Configuration --no-restore

Write-Host "Running tests ..."
dotnet test $solution --configuration $Configuration --no-build
