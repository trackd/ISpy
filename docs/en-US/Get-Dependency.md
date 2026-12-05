---
external help file: ISpy.dll-Help.xml
Module Name: ISpy
online version: https://github.com/trackd/ISpy/blob/main/docs/en-US/Get-Dependency.md
schema: 2.0.0
---

# Get-Dependency

## SYNOPSIS

Lists the assembly references declared by a .NET library.

## SYNTAX

```powershell
Get-Dependency [[-Path] <string>] [[-TypeName] <string>] [-ExternalOnly] [<CommonParameters>]
```

## DESCRIPTION

Shows the names, versions, cultures, and public-key tokens of assemblies referenced by a library. Referenced assemblies do not need to be installed: this command lists declared references, not whether they can be found or loaded.

## EXAMPLES

### Example 1: List a library's references

```powershell
Get-Dependency -Path ./Library.dll
```

Lists the assemblies referenced by Library.dll.

### Example 2: Inspect a loaded module's references

```powershell
Get-Module ISpy | Get-Dependency -ExternalOnly
```

Lists references from the loaded ISpy assembly, excluding references to itself.

### Example 3: Find references to a particular assembly

```powershell
Get-ChildItem ./lib -Filter *.dll | Get-Dependency | Where-Object Name -EQ System.Text.Json
```

Finds libraries in the directory that declare a reference to System.Text.Json.

## PARAMETERS

### -ExternalOnly

Exclude references to the assembly being inspected.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -Path

Accepts an assembly path, file, reflection assembly or type, binary cmdlet/module, or an ISpy result that identifies an assembly file.

```yaml
Type: String
Aliases: AssemblyPath, PSPath, FilePath
Required: False
Position: 0
Accept pipeline input: True (ByValue, ByPropertyName)
```

### -TypeName

The name of a loaded type whose assembly references should be listed. Used when -Path is omitted.

```yaml
Type: String
Required: False
Position: 1
Accept pipeline input: False
```

## INPUTS

Accepts an assembly path, file, reflection assembly or type, binary cmdlet/module, or an ISpy result that identifies an assembly file.

## OUTPUTS

ISpy.Models.ISpyDependencyInfo. One object per assembly reference.

## RELATED LINKS

[Get-AssemblyInfo](Get-AssemblyInfo.md)
[Test-AssemblyCompatibility](Test-AssemblyCompatibility.md)
