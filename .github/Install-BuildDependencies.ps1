#Requires -Version 7.6
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$requirements = Import-PowerShellDataFile (Join-Path $projectRoot 'requirements.psd1')
$modulePath = Join-Path $projectRoot '.tools/Modules'
$env:PSModulePath = $modulePath + [IO.Path]::PathSeparator + $env:PSModulePath
$requiredModules = @($requirements.GetEnumerator())
# PowerShell 7.6 includes PSResourceGet; use it to restore build tools at or above their minimum versions.
Import-Module Microsoft.PowerShell.PSResourceGet -ErrorAction Stop
$mirror = Get-PSResourceRepository -Name pwsh.gallery -ErrorAction SilentlyContinue
if (-not $mirror) {
    Register-PSResourceRepository -Name pwsh.gallery -Uri https://pwsh.gallery/index.json -Priority 1 -Trusted
}
elseif ($mirror.Uri -ne [uri]'https://pwsh.gallery/index.json') {
    throw 'The pwsh.gallery repository must use https://pwsh.gallery/index.json.'
}
elseif ($mirror.Priority -ne 1 -or -not $mirror.Trusted) {
    Set-PSResourceRepository -Name pwsh.gallery -Priority 1 -Trusted
}
$gallery = Get-PSResourceRepository -Name PSGallery -ErrorAction SilentlyContinue
if (-not $gallery) {
    Register-PSResourceRepository -PSGallery -Priority 50
}
elseif ($gallery.Priority -ne 50) {
    Set-PSResourceRepository -Name PSGallery -Priority 50
}
foreach ($module in $requiredModules) {
    if (Get-Module -ListAvailable -FullyQualifiedName @{
        ModuleName = $module.Key; ModuleVersion = $module.Value
    } | Where-Object { -not $_.PrivateData.PSData.Prerelease }) { continue }
    New-Item -ItemType Directory -Path $modulePath -Force | Out-Null
    $restored = $false
    $restoreErrors = [Collections.Generic.List[string]]::new()
    # A terminating error from one repository must not prevent the next attempt.
    foreach ($repositoryName in @('pwsh.gallery', 'PSGallery')) {
        try {
            Save-PSResource -Name $module.Key -Version "[$($module.Value),)" -Path $modulePath `
                -Repository $repositoryName -TrustRepository -Quiet -ErrorAction Stop
            if (-not (Get-Module -ListAvailable -FullyQualifiedName @{
                ModuleName = $module.Key; ModuleVersion = $module.Value
            } | Where-Object { -not $_.PrivateData.PSData.Prerelease })) {
                throw 'Restore returned without making a compatible stable module available.'
            }
            $restored = $true
            break
        }
        catch {
            $restoreErrors.Add("${repositoryName}: $($_.Exception.Message)")
            Write-Verbose "Build dependency $($module.Key) restore failed from ${repositoryName}: $($_.Exception.Message)"
        }
    }
    if (-not $restored) {
        throw "Could not restore build dependency $($module.Key) >= $($module.Value). $($restoreErrors -join '; ')"
    }
}
foreach ($module in $requiredModules) {
    $installed = Get-Module -ListAvailable -FullyQualifiedName @{
        ModuleName = $module.Key; ModuleVersion = $module.Value
    } | Where-Object { -not $_.PrivateData.PSData.Prerelease } | Sort-Object Version -Descending | Select-Object -First 1
    if (-not $installed) {
        throw "Build dependency $($module.Key) $($module.Value) is not available after bootstrap."
    }
    $installed.Path
}
