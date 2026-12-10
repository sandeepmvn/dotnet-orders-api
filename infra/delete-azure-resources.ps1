<#
.SYNOPSIS
  Deletes the lab's resource group (web app, plan, managed identity) to stop costs.
#>
param(
    [string]$ResourceGroup = 'rg-orders-api-dotnet',
    [switch]$Force          # skip the confirmation prompt
)

$ErrorActionPreference = 'Stop'

if (-not $Force) {
    $answer = Read-Host "Delete resource group '$ResourceGroup' and EVERYTHING in it? (y/N)"
    if ($answer -notin @('y', 'Y', 'yes')) { Write-Host 'Cancelled.'; return }
}

& az group delete --name $ResourceGroup --yes --no-wait
if ($LASTEXITCODE -ne 0) { throw "az group delete failed (exit code $LASTEXITCODE)" }
Write-Host "Deletion of '$ResourceGroup' started (runs in the background)."
