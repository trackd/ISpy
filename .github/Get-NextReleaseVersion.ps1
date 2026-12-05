<#
.SYNOPSIS
Selects the next three-component module release version.
.DESCRIPTION
Starts from the highest stable manifest or published version. Ignores prereleases.
.PARAMETER Version
Current manifest version.
.PARAMETER PublishedVersion
Published package versions.
.PARAMETER Increment
Minor resets the build component; Build increments it for bugfixes.
.EXAMPLE
./.github/Get-NextReleaseVersion.ps1 -Version 0.6.0 -Increment Minor
.EXAMPLE
./.github/Get-NextReleaseVersion.ps1 -Version 0.6.0 -PublishedVersion 0.6.2 -Increment Build
.OUTPUTS
System.Version
.NOTES
Does not modify files or publish anything.
#>
param([Parameter(Mandatory)][version]$Version,
    [AllowNull()][AllowEmptyCollection()][string[]]$PublishedVersion = @(),
    [ValidateSet('Minor', 'Build')][string]$Increment = 'Minor')
$baseVersion = $Version
foreach ($published in $PublishedVersion) {
    if ($published -like '*-*') { continue }
    $stableVersion = [version](($published -split '\+', 2)[0])
    if ($stableVersion -gt $baseVersion) { $baseVersion = $stableVersion }
}
if ($Increment -eq 'Build') {
    [version]::new($baseVersion.Major, $baseVersion.Minor, [Math]::Max(0, $baseVersion.Build) + 1)
}
else { [version]::new($baseVersion.Major, $baseVersion.Minor + 1, 0) }
