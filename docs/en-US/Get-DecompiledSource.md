---
external help file: ISpy.dll-Help.xml
Module Name: ISpy
online version: https://github.com/trackd/ISpy/blob/main/docs/en-US/Get-DecompiledSource.md
schema: 2.0.0
---

# Get-DecompiledSource

## SYNOPSIS

Returns decompiled C# source and type information.

## SYNTAX

```powershell
Get-DecompiledSource [[-Path] <string>] [[-TypeName] <string>] [-Settings <DecompilerSettings>] [-Decompiler <CSharpDecompiler>] [<CommonParameters>]
```

## DESCRIPTION

Decompile a library into source objects, one per type. Use -TypeName to select a single type; without -Path, the type is found among loaded assemblies. Each result contains Source, TypeName, AssemblyPath, and Success. Use Expand-Type for interactive method inspection, or Export-DecompiledSource to write separate source files.

## EXAMPLES

### Example 1: Read source from a library

```powershell
Get-DecompiledSource -Path ./Library.dll | Select-Object TypeName, Success
```

Decompiles the library and lists the types processed.

### Example 2: Save a type's source

```powershell
Get-DecompiledSource -Path ./Library.dll -TypeName MyLibrary.Service | Select-Object -ExpandProperty Source | Set-Content ./Service.cs
```

Writes the selected type's C# source to a file.

### Example 3: Read a loaded type's source

```powershell
Get-DecompiledSource -TypeName System.Management.Automation.PSObject
```

Finds PSObject in the current PowerShell session and returns its source result.

## PARAMETERS

### -Decompiler

A decompiler from New-Decompiler to reuse for this assembly.

```yaml
Type: CSharpDecompiler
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

### -Settings

Settings from New-DecompilerSetting to control C# syntax and formatting.

```yaml
Type: DecompilerSettings
Required: False
Position: Named
Accept pipeline input: False
```

### -TypeName

The full name of a type to decompile. Omit to decompile all types in the assembly. Without -Path, searches loaded types.

```yaml
Type: String
Required: False
Position: 1
Accept pipeline input: False
```

## INPUTS

Accepts an assembly path, file, reflection assembly or type, binary cmdlet/module, or an ISpy result that identifies an assembly file.

## OUTPUTS

ISpy.Models.ISpyDecompilationResult. Contains Source, Success, TypeName, AssemblyPath, MethodNames, and MetadataTokens.

## RELATED LINKS

[Expand-Type](Expand-Type.md)
[Export-DecompiledSource](Export-DecompiledSource.md)
