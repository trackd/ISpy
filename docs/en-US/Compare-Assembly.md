---
external help file: ISpy.dll-Help.xml
Module Name: ISpy
online version: https://github.com/trackd/ISpy/blob/main/docs/en-US/Compare-Assembly.md
schema: 2.0.0
---

# Compare-Assembly

## SYNOPSIS

Shows API changes between two versions of a .NET library.

## SYNTAX

```powershell
Compare-Assembly [-ReferencePath] <string> [-DifferencePath] <string> [-IncludeAll] [-IncludeSource] [-IncludeMetadata] [-AllowNameMismatch] [<CommonParameters>]
```

## DESCRIPTION

Compare two versions of a library to see added, removed, and changed types and members. The default comparison covers public and protected APIs. Use -IncludeAll to include private and internal declarations, including generated implementation types.

Each result contains Before, After, and Differences. Differences identifies the declaration, what changed, and the old and new values. Type results also summarize changes to their members.

Method bodies are excluded by default. Add -IncludeSource to compare decompiled C# and display git-style source diffs. Use Test-AssemblyCompatibility when you need an assessment of breaking changes.

The assemblies must have the same assembly name unless you specify -AllowNameMismatch. Filenames can differ.

## EXAMPLES

### Example 1: Inspect API changes

```powershell
$changes = Compare-Assembly ./old/Library.dll ./new/Library.dll
$changes | ForEach-Object Differences | Format-Table ChangeKind, EntityKind, Change, Before, After, FullName
```

Shows changed declarations and their old and new values.

### Example 2: Review source changes

```powershell
Compare-Assembly ./old/Library.dll ./new/Library.dll -IncludeSource
```

Adds method-body changes and displays source diffs.

### Example 3: Compare several builds

```powershell
Get-ChildItem ./builds/*/Library.dll | Compare-Assembly -ReferencePath ./baseline/Library.dll
```

Compares each candidate against the same baseline. DifferencePath identifies the candidate.

### Example 4: Save changes for another tool

```powershell
$changes = @(Compare-Assembly ./old/Library.dll ./new/Library.dll -ErrorAction Stop)
ConvertTo-Json -InputObject $changes -Depth 50 -EnumsAsStrings | Set-Content ./changes.json
```

Exports structured changes as a JSON array. Increase Depth if PowerShell warns that the output is truncated.

## PARAMETERS

### -AllowNameMismatch

Allow comparison of assemblies with different assembly names.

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

### -IncludeAll

Include private and internal declarations. By default, only public and protected APIs in externally visible types are compared.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -IncludeMetadata

Add diagnostic locations to differences. Use Path, BeforePath, and AfterPath to locate a value in the Before or After result.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -IncludeSource

Compare decompiled source as well as API metadata. Adds method-body changes and SourceDiff to results where source differs.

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

ISpy.Models.ISpyAssemblyChange. One object per changed declaration or assembly detail. Unchanged assemblies produce no output.

## NOTES

Compare assemblies built for the same target framework. Keep required dependencies available beside each assembly. A failed comparison reports an error for that candidate and continues by default; use -ErrorAction Stop to stop on an error. Source diffs describe decompiled code, not patches to your original source files.

## RELATED LINKS

[Test-AssemblyCompatibility](Test-AssemblyCompatibility.md)
[Expand-Type](Expand-Type.md)
