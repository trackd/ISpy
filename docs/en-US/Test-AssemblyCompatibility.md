---
external help file: ISpy.dll-Help.xml
Module Name: ISpy
online version: https://github.com/trackd/ISpy/blob/main/docs/en-US/Test-AssemblyCompatibility.md
schema: 2.0.0
---

# Test-AssemblyCompatibility

## SYNOPSIS

Checks a library update for breaking public API changes.

## SYNTAX

```powershell
Test-AssemblyCompatibility [-ReferencePath] <string> [-DifferencePath] <string> [-IncludeMetadata] [-IncludeInformation] [-AllowNameMismatch] [<CommonParameters>]
```

## DESCRIPTION

Assess two versions of a library before upgrading a dependency. Checks public and protected APIs for changes such as removed methods, changed parameter or return types, added required parameters, and changed property access.

Returns a report for each candidate assembly. HasBreakingChanges is true when a breaking change is detected. RequiresReview is true when a change needs closer inspection. Findings explains the issues; Findings.Changes contains the old and new values.

Routine additions and version changes are omitted unless -IncludeInformation is specified. Add -IncludeMetadata when you need full declaration details for a finding.

The assemblies must have the same assembly name unless -AllowNameMismatch is specified. Compare assemblies built for the same target framework. This assessment does not test runtime behavior or guarantee that an update is safe for your application.

## EXAMPLES

### Example 1: Review an update

```powershell
$report = Test-AssemblyCompatibility ./old/Library.dll ./new/Library.dll -ErrorAction Stop
$report.Findings
$report.Findings.Changes | Format-Table Subject, Before, After
```

Shows detected issues and the values that changed.

### Example 2: Check an update in a build job

```powershell
$report = Test-AssemblyCompatibility ./old/Library.dll ./new/Library.dll -ErrorAction Stop
$report | ConvertTo-Json -Depth 50 -EnumsAsStrings | Set-Content ./compatibility.json
if ($report.HasBreakingChanges -or $report.RequiresReview) { throw 'Library update needs review.' }
```

Saves the findings and fails the job when the update needs attention. Restore both library versions before running the check.

### Example 3: Assess several candidates

```powershell
Get-Item ./candidate-a/Library.dll, ./candidate-b/Library.dll | Test-AssemblyCompatibility -ReferencePath ./baseline/Library.dll
```

Returns a separate report for each candidate.

## PARAMETERS

### -AllowNameMismatch

Allow comparison of assemblies with different assembly names. A name change can itself be a breaking change.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -DifferencePath

The updated assembly. Accepts an assembly path, file, reflection assembly or type, binary cmdlet/module, or an ISpy result that identifies an assembly file. You can pipe candidates to this parameter.

```yaml
Type: String
Aliases: Path, AssemblyPath, FilePath, FullName, PSPath
Required: True
Position: 1
Accept pipeline input: True (ByValue, ByPropertyName)
```

### -IncludeInformation

Include informational findings, such as version changes and routine additions, alongside breaking changes and review findings.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -IncludeMetadata

Include full Before/After declaration details, supporting evidence, and available alternative signatures under each finding's Metadata property.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -ReferencePath

The original assembly. Accepts an assembly path, file, reflection assembly or type, binary cmdlet/module, or an ISpy result that identifies an assembly file.

```yaml
Type: String
Required: True
Position: 0
Accept pipeline input: False
```

## INPUTS

Accepts an assembly path, file, reflection assembly or type, binary cmdlet/module, or an ISpy result that identifies an assembly file.

## OUTPUTS

ISpy.Models.ISpyCompatibilityReport. Status is BreakingChangesDetected, ReviewRequired, or NoBreakingChangesDetected. HasBreakingChanges and RequiresReview can both be true.

## NOTES

Keep required dependencies available beside each assembly. If analysis fails, the cmdlet reports an error and produces no report for that candidate; the pipeline continues by default. Use -ErrorAction Stop in automation so an analysis failure cannot be mistaken for a successful check. Use Compare-Assembly -IncludeSource to review method bodies.

## RELATED LINKS

[Compare-Assembly](Compare-Assembly.md)
[Get-Dependency](Get-Dependency.md)
