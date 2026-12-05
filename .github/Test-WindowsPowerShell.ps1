# Runs only in the explicit Windows PowerShell 5.1 compatibility leg.
[CmdletBinding()]
param([string]$ModulePath)
$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrEmpty($ModulePath)) { $ModulePath = Join-Path $PSScriptRoot '../output/ISpy.psd1' }
Import-Module $ModulePath -ErrorAction Stop
$module = Get-Module ISpy
if (($module | Get-AssemblyInfo).TargetFramework -ne '.NETStandard,Version=v2.0') { throw 'Expected the netstandard2.0 artifact.' }
$cached = [Math]::Truncate | Expand-Type -Metadata -ErrorAction Stop
$warm = [Math]::Truncate | Expand-Type -Metadata -ErrorAction Stop
$fresh = [Math]::Truncate | Expand-Type -Metadata -NoCache -ErrorAction Stop
if ($cached.Source -cne $warm.Source -or $warm.Source -cne $fresh.Source) { throw 'Cached method expansion differs.' }
$report = Test-AssemblyCompatibility $module $module -ErrorAction Stop
if ($report.Status.ToString() -ne 'NoBreakingChangesDetected') { throw 'Identical compatibility check failed.' }
Write-Output "Windows PowerShell $($PSVersionTable.PSVersion): import, pipeline, source and compatibility checks passed."
