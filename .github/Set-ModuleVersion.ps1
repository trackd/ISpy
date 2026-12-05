#Requires -Version 7.4
[CmdletBinding(SupportsShouldProcess)]
param([Parameter(Mandatory)][version]$Version, [string]$Path)
$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrEmpty($Path)) { $Path = Join-Path $PSScriptRoot '../module/ISpy.psd1' }
$content = Get-Content -LiteralPath $Path -Raw
$pattern = [regex]::new("(?m)^(\s*ModuleVersion\s*=\s*)'[^']+'")
if ($pattern.Matches($content).Count -ne 1) { throw "Expected one ModuleVersion declaration in $Path." }
$updated = $pattern.Replace($content, { param($match) "$($match.Groups[1].Value)'$Version'" })
if ($PSCmdlet.ShouldProcess($Path, "Set module version to $Version")) {
    [IO.File]::WriteAllText([IO.Path]::GetFullPath($Path), $updated)
}
