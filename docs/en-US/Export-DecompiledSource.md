---
external help file: ISpy.dll-Help.xml
Module Name: ISpy
online version: https://github.com/trackd/ISpy/blob/main/docs/en-US/Export-DecompiledSource.md
schema: 2.0.0
---

# Export-DecompiledSource

## SYNOPSIS

Writes decompiled C# types to source files.

## SYNTAX

```powershell
Export-DecompiledSource [-Path] <string> [-OutputPath] <string> [-TypeNames <string[]>] [-Namespace <string>] [-CreateNamespaceDirectories] [-Settings <DecompilerSettings>] [-Decompiler <CSharpDecompiler>] [-Force] [-WhatIf] [-Confirm] [<CommonParameters>]
```

## DESCRIPTION

Export one C# file per type into a directory. Select types by full name with -TypeNames, or select a namespace with -Namespace. Use -CreateNamespaceDirectories to organize files into namespace directories. Existing files are skipped unless -Force is specified. Use -WhatIf to preview writes.

## EXAMPLES

### Example 1: Export a library

```powershell
Export-DecompiledSource -Path ./Library.dll -OutputPath ./source
```

Writes source files for the library's types.

### Example 2: Export selected types

```powershell
Export-DecompiledSource -Path ./Library.dll -OutputPath ./source -TypeNames MyLibrary.Customer, MyLibrary.Order
```

Exports only the two named types.

### Example 3: Preview an export

```powershell
Export-DecompiledSource -Path ./Library.dll -OutputPath ./source -CreateNamespaceDirectories -Force -WhatIf
```

Shows the files that would be written without creating directories or changing files.

## PARAMETERS

### -CreateNamespaceDirectories

Place source files in subdirectories matching their namespaces.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -Decompiler

A decompiler from New-Decompiler to reuse for this assembly.

```yaml
Type: CSharpDecompiler
Required: False
Position: Named
Accept pipeline input: False
```

### -Force

Overwrite existing source files. Confirm and WhatIf still apply.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -Namespace

Export types in this namespace when -TypeNames is omitted. Matching ignores case.

```yaml
Type: String
Required: False
Position: Named
Accept pipeline input: False
```

### -OutputPath

The destination directory. It is created when source files are written.

```yaml
Type: String
Required: True
Position: 1
Accept pipeline input: False
```

### -Path

Accepts an assembly path, file, reflection assembly or type, binary cmdlet/module, or an ISpy result that identifies an assembly file.

```yaml
Type: String
Aliases: AssemblyPath, PSPath, FilePath
Required: True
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

### -TypeNames

Full names of the types to export. When supplied, this selection takes precedence over -Namespace.

```yaml
Type: String[]
Required: False
Position: Named
Accept pipeline input: False
```

## INPUTS

Accepts an assembly path, file, reflection assembly or type, binary cmdlet/module, or an ISpy result that identifies an assembly file.

## OUTPUTS

ISpy.Models.ISpyExportResult. One result for each successfully written file, including TypeName and FilePath.

## RELATED LINKS

[Get-DecompiledSource](Get-DecompiledSource.md)
[Get-Type](Get-Type.md)
