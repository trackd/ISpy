[CmdletBinding()]
param([Parameter(Mandatory)][version]$Version, [Parameter(Mandatory)][string]$Path)
$ErrorActionPreference = 'Stop'
$files = @(Get-ChildItem -LiteralPath $Path -File -Recurse)
$expected = "ISpy.$Version.nupkg"
if ($files.Count -ne 1 -or $files[0].Name -cne $expected) {
    throw "Expected exactly one release asset named $expected and no unrelated files."
}
$files
