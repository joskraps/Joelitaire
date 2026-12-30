#Requires -Version 7.0
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$hostsDirectory = Join-Path (Split-Path -Parent $PSScriptRoot) 'src/Host'

function Merge-Settings($base, $overrides) {
    foreach ($key in $overrides.Keys) {
        if ($base[$key] -is [System.Collections.IDictionary] -and $overrides[$key] -is [System.Collections.IDictionary]) {
            Merge-Settings $base[$key] $overrides[$key]
        } else {
            $base[$key] = $overrides[$key]
        }
    }
}

function New-LocalSettings($project, $settings) {
    $path = Join-Path $hostsDirectory "$project/appsettings.Local.json"
    if (Test-Path -LiteralPath $path) {
        Write-Output "Kept $path"
        return
    }
    New-Item -Path $path -Value ($settings | ConvertTo-Json -Depth 30) -ErrorAction Stop | Out-Null
    Write-Output "Created $path"
}

$appHost = Get-Content -LiteralPath (Join-Path $hostsDirectory 'Joelitaire.AppHost/appsettings.json') -Raw | ConvertFrom-Json -AsHashtable
$api = Get-Content -LiteralPath (Join-Path $hostsDirectory 'Joelitaire.Api/appsettings.json') -Raw | ConvertFrom-Json -AsHashtable
$development = Get-Content -LiteralPath (Join-Path $hostsDirectory 'Joelitaire.Api/appsettings.Development.json') -Raw | ConvertFrom-Json -AsHashtable
Merge-Settings $api $development

New-LocalSettings 'Joelitaire.AppHost' $appHost
New-LocalSettings 'Joelitaire.Api' $api
New-LocalSettings 'Joelitaire.DbMigrator' ([ordered]@{ DatabaseOptions = $api.DatabaseOptions })
