<#
.SYNOPSIS
  Creates the Azure resources for the Orders API lab and sets up passwordless
  (OIDC) deployment from GitHub Actions.
.EXAMPLE
  ./infra/create-azure-resources.ps1 -AppName orders-api-jdoe-123 -GitHubRepo jdoe/dotnet-orders-api
#>
param(
    [string]$ResourceGroup = 'rg-orders-api-dotnet',
    [string]$Location      = 'centralindia',
    [Parameter(Mandatory)][string]$AppName,      # globally unique -> <AppName>.azurewebsites.net
    [Parameter(Mandatory)][string]$GitHubRepo,   # "owner/repo"
    [string]$Sku           = 'B1'
)

$ErrorActionPreference = 'Stop'

# Run an az command and stop if it fails. Returns the command output.
function Invoke-Az {
    $out = & az @args
    if ($LASTEXITCODE -ne 0) { throw "az $($args -join ' ') failed (exit code $LASTEXITCODE)" }
    return $out
}

$PlanName     = "plan-$AppName"
$IdentityName = "id-$AppName-deploy"

Write-Host "1/7 Resource group $ResourceGroup"
Invoke-Az group create --name $ResourceGroup --location $Location --output none

Write-Host "2/7 App Service plan $PlanName ($Sku, Linux)"
Invoke-Az appservice plan create --name $PlanName --resource-group $ResourceGroup --location $Location --sku $Sku --is-linux --output none

Write-Host "3/7 Web app $AppName"
# Check available runtimes with: az webapp list-runtimes --os linux
Invoke-Az webapp create --name $AppName --resource-group $ResourceGroup --plan $PlanName --runtime "DOTNETCORE:10.0" --output none

Write-Host "4/7 Health check path /health"
Invoke-Az resource update --resource-group $ResourceGroup --namespace Microsoft.Web --parent "sites/$AppName" `
    --resource-type config --name web --set properties.healthCheckPath=/health --output none

Write-Host "5/7 Managed identity $IdentityName"
$clientId    = Invoke-Az identity create --name $IdentityName --resource-group $ResourceGroup --location $Location --query clientId --output tsv
$principalId = Invoke-Az identity show   --name $IdentityName --resource-group $ResourceGroup --query principalId --output tsv
$webAppId    = Invoke-Az webapp show     --name $AppName --resource-group $ResourceGroup --query id --output tsv

Write-Host "6/7 Role 'Website Contributor' on the web app"
# A newly created identity may need a moment to replicate in Entra ID.
Invoke-Az role assignment create --assignee-object-id $principalId --assignee-principal-type ServicePrincipal `
    --role "Website Contributor" --scope $webAppId --output none

Write-Host "7/7 Federated credential for GitHub environment 'production'"
Invoke-Az identity federated-credential create --name github-production --identity-name $IdentityName `
    --resource-group $ResourceGroup `
    --issuer "https://token.actions.githubusercontent.com" `
    --subject "repo:${GitHubRepo}:environment:production" `
    --audiences "api://AzureADTokenExchange" --output none

# GitHub may send an ID-based OIDC subject (repo:owner@ownerId/repo@repoId:environment:production).
# Trust that form too, looking up the IDs with the GitHub CLI.
$owner, $repo = $GitHubRepo.Split('/')
$ownerId = gh api "repos/$GitHubRepo" --jq .owner.id 2>$null
$repoId  = gh api "repos/$GitHubRepo" --jq .id 2>$null
$ids = "$owner@$ownerId/$repo@$repoId"
if ($LASTEXITCODE -eq 0 -and $ownerId -and $repoId) {
    Invoke-Az identity federated-credential create --name github-production-ids --identity-name $IdentityName `
        --resource-group $ResourceGroup `
        --issuer "https://token.actions.githubusercontent.com" `
        --subject "repo:${ids}:environment:production" `
        --audiences "api://AzureADTokenExchange" --output none
} else {
    Write-Warning "GitHub CLI not available: if Azure login fails with AADSTS700213, add a federated credential with the subject shown in the error."
}

$tenantId       = Invoke-Az account show --query tenantId --output tsv
$subscriptionId = Invoke-Az account show --query id --output tsv

Write-Host ""
Write-Host "Done. App URL: https://$AppName.azurewebsites.net" -ForegroundColor Green
Write-Host ""
Write-Host "Set these in GitHub (Settings > Secrets and variables > Actions):"
Write-Host "  Secret   AZURE_CLIENT_ID       = $clientId"
Write-Host "  Secret   AZURE_TENANT_ID       = $tenantId"
Write-Host "  Secret   AZURE_SUBSCRIPTION_ID = $subscriptionId"
Write-Host "  Variable AZURE_WEBAPP_NAME     = $AppName"
Write-Host ""
Write-Host "Or run these commands (GitHub CLI):"
Write-Host "  gh secret set AZURE_CLIENT_ID --body `"$clientId`" --repo $GitHubRepo"
Write-Host "  gh secret set AZURE_TENANT_ID --body `"$tenantId`" --repo $GitHubRepo"
Write-Host "  gh secret set AZURE_SUBSCRIPTION_ID --body `"$subscriptionId`" --repo $GitHubRepo"
Write-Host "  gh variable set AZURE_WEBAPP_NAME --body `"$AppName`" --repo $GitHubRepo"
