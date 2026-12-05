---
external help file: ISpy.dll-Help.xml
Module Name: ISpy
online version: https://github.com/trackd/ISpy
schema: 2.0.0
---

# Test-AssemblyCompatibility

## SYNOPSIS

Assesses public API metadata for breaking changes during a library upgrade.

## SYNTAX

```powershell
Test-AssemblyCompatibility [-ReferencePath] <String> [-DifferencePath] <String> [-IncludeMetadata] [-IncludeInformation] [-AllowNameMismatch] [<CommonParameters>]
```

## DESCRIPTION

Returns one ISpyCompatibilityReport per updated assembly, including when there are no findings. Reuses the detached public/protected metadata contracts used by Compare-Assembly. Target assemblies are read as metadata and are not loaded for execution. Method bodies are not decompiled. Compare matching target-framework and runtime assets from the old and new packages.

Both files must have the same simple assembly name (case-insensitive), read from metadata rather than filenames. A mismatch emits AssemblyNameMismatch before contract analysis and produces no successful report for that candidate. AllowNameMismatch explicitly enables comparisons across different libraries; assembly-name changes then produce breaking AssemblyIdentityChanged findings. Version, culture and public-key changes do not require this override.

Report schema version 2 uses focused findings with six properties: RuleId, Severity, Impact, Identity, Message and Changes. Changes contains Subject plus typed Before/After values. For example, Parameter count.IsOptional changes from boolean true to false; removed declarations use concise signature/type descriptions. Available signatures lists current same-name declarations without guessing which overload replaces a missing signature. Inspect $report.Findings.Changes for a small, readable change table.

IncludeMetadata adds a Metadata property to findings with full Before/After snapshots, raw JSON Pointer Evidence and Candidates. This is opt-in because it contains detailed object graphs. Assembly-attribute snapshots/evidence omit ignored generated version attributes. Compare-Assembly retains the complete raw inventory. IncludeInformation includes routine informational findings; they are omitted by default. AssemblyFileVersionAttribute, AssemblyInformationalVersionAttribute and AssemblyVersionAttribute do not trigger attribute review findings.

Rule set 2.3 detects removed declarations, reduced accessibility, static/abstract/sealed changes, changed declared return/value types, removed virtual/extension contracts, readonly fields, missing/restricted/init-only accessors, optional parameters becoming required, renamed parameters, ref/out/in changes and removed params syntax. Adding a parameter, even an optional one, replaces the old binary signature unless the original overload remains. Named-argument and optional-to-required findings affect source compatibility without claiming binary incompatibility.

Added abstract members and newly added abstract property/event accessors affect existing implementers. CLR type identities normalize dynamic/native-integer annotations and tuple wrappers recursively, while tuple element defining assembly scopes are preserved. Annotation-only changes remain review findings rather than binary type changes. Added overloads require review when a previous overload remains. Unique replacements use SignatureChanged; ambiguous groups retain removed-signature findings with available alternatives. Changed generic constraints, nullability/tuple metadata, model fields/properties, defaults/constants, contract attributes and unclassified metadata require review. Required-member, PowerShell binding, OutputType and serializer attributes are not fully interpreted. Simple added declarations and assembly version changes are informational and require IncludeInformation. Assembly name/culture/key changes are breaking. Missing declarations require review when forwarding/exported types or nontrivial inheritance could preserve lookup.

HasBreakingChanges identifies Breaking findings; RequiresReview identifies Review findings independently. Status is BreakingChangesDetected, ReviewRequired, or NoBreakingChangesDetected, in that precedence. SchemaVersion and RuleSetVersion accompany every report. NoBreakingChangesDetected means no issue was identified by these metadata rules; it is not proof of behavioral compatibility. Private changes and method-body changes are outside this assessment. Full inherited lookup, forwarding resolution, consumer usage, target-framework/package asset selection, transitive dependency analysis, platform support, serialization behavior and runtime implementation changes are not proven by this report. Compare-Assembly -IncludeSource supplies source-level evidence for further review.

## EXAMPLES

Rule set 2.3 pairs a single removed and single added member in the same declaring type/name/kind group into SignatureChanged. Changes contains both signatures plus typed parameter Type, Position, IsOptional, defaults and reference-kind deltas. Replacing a signature affects binary and source callers, including method-group/delegate conversions when only optional parameters are appended. Multiple possible replacements remain separate removals with available candidates. Retained overloads are not paired away. IncludeMetadata preserves the original before/after declaration identities.

Attributes match by type and constructor, with AssemblyMetadataAttribute entries matched by their Key. Named arguments match by kind and name; constructor arguments retain positional ordering. Exact repeated attributes match first, and a single unmatched pair can be compared; ambiguous repeats remain additions/removals. Attribute ordering alone produces no metadata finding. Source diffs can still show textual ordering changes when IncludeSource is used with Compare-Assembly.

### Example 1: Assess a dependency update

```powershell
PS C:\> $report = Test-AssemblyCompatibility ./old/Library.dll ./new/Library.dll -ErrorAction Stop
PS C:\> $report.Findings | Select-Object Severity, Impact, RuleId, Identity, Message
```

Reviews the public contract without source decompilation. Use $report.Findings.Changes | Format-Table Subject, Before, After for focused differences. Add IncludeMetadata when full declaration contracts are needed.

### Example 2: Gate a Dependabot validation job

```powershell
PS C:\> $report = Test-AssemblyCompatibility $oldAssembly $newAssembly -ErrorAction Stop
PS C:\> ConvertTo-Json -InputObject $report -Depth 50 -EnumsAsStrings | Set-Content ./compatibility.json
PS C:\> if ($report.HasBreakingChanges -or $report.RequiresReview) { throw 'Dependency update requires review; see compatibility.json.' }
```

Run after restoring both package versions into separate directories and selecting the same target-framework asset. A job can upload compatibility.json for a developer or AI reviewer. ErrorAction Stop ensures failed or unresolved analysis cannot be mistaken for a successful report. This command assesses assemblies; it does not fetch packages, read Dependabot alerts, post comments or approve updates. Adjust review policy explicitly for the consuming project.

### Example 3: Compare multiple candidates against one baseline

```powershell
PS C:\> Get-Item ./candidate-a/Library.dll, ./candidate-b/Library.dll | Test-AssemblyCompatibility -ReferencePath ./baseline/Library.dll
```

Emits independent reports with ReferencePath and DifferencePath. The baseline metadata is read once per invocation; findings and status are not combined across candidates.

## PARAMETERS

### -AllowNameMismatch

Allow different simple assembly names. By default, mismatched names emit AssemblyNameMismatch before contract analysis. The pipeline can continue to later candidates; use ErrorAction Stop to terminate on a mismatch.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -IncludeMetadata

Add full snapshots, raw evidence and candidate declarations under each finding's Metadata property. Default findings contain only focused Changes. Use this for advanced developer/AI tools that need the full contract graph.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -IncludeInformation

Include informational findings such as assembly version changes and ordinary additions. They do not set RequiresReview or HasBreakingChanges. Generated version attributes remain excluded from attribute review.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -ReferencePath

Original assembly file. Accepts paths, FileInfo, Assembly, Type, MemberInfo, binary cmdlet/module and supported ISpy results identifying an assembly.

```yaml
Type: String
Required: True
Position: 0
Accept pipeline input: False
```

### -DifferencePath

Updated assembly file or supported assembly object. Property records may supply Path, AssemblyPath, FilePath, FullName or PSPath. Each pipeline record produces an independent report against ReferencePath.

```yaml
Type: String
Aliases: Path, AssemblyPath, FilePath, FullName, PSPath
Required: True
Position: 1
Accept pipeline input: True (ByValue, ByPropertyName)
```

## INPUTS

System.String, System.IO.FileInfo, System.Reflection.Assembly, System.Type, System.Reflection.MemberInfo, System.Reflection.Module, System.Management.Automation.CmdletInfo, System.Management.Automation.PSModuleInfo

## OUTPUTS

ISpy.Models.ISpyCompatibilityReport

## NOTES

Use ErrorAction Stop in automation. An input or dependency-read failure emits an error and no successful report for that candidate. A report's findings are structured data, not formatted text to parse.

## RELATED LINKS

[Compare-Assembly](Compare-Assembly.md)
[Microsoft compatibility rules](https://learn.microsoft.com/en-us/dotnet/core/compatibility/library-change-rules)
