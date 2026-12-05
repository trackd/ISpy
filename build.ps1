#! /usr/bin/pwsh
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',
    [switch]$SkipHelp,
    [switch]$SkipTests,
    [Switch]$BuildAndTestOnly,
    [string] $Task
)

$ErrorActionPreference = 'Stop'
# Helper function to get paths
$buildparams = @{
    Configuration = $Configuration
    SkipHelp      = $SkipHelp.IsPresent
    SkipTests     = $SkipTests.IsPresent
    File          = Join-Path $PSScriptRoot 'ISpy.build.ps1'
    Task          = 'All'
    Result        = 'Result'
}
$moduleImports = @(& (Join-Path $PSScriptRoot '.github/Install-BuildDependencies.ps1'))

if ($task) {
    $buildparams.Task = $task
}
elseif ($BuildAndTestOnly) {
    $buildparams.Task = 'BuildAndTest'
}

$worker = {
    param($parameters, $moduleImports)
    $ErrorActionPreference = 'Stop'
    foreach ($module in $moduleImports) {
        Import-Module -Name $module -ErrorAction Stop
    }
    Invoke-Build @parameters
}
$powerShellPath = Join-Path $PSHOME $(if ($IsWindows) { 'pwsh.exe' } else { 'pwsh' })
& $powerShellPath -NoProfile -NonInteractive -Command $worker -args $buildparams, $moduleImports
if ($LASTEXITCODE -ne 0) { throw "Module build failed (exit $LASTEXITCODE)." }
