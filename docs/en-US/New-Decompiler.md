---
external help file: ISpy.dll-Help.xml
Module Name: ISpy
online version: https://github.com/trackd/ISpy/blob/main/docs/en-US/New-Decompiler.md
schema: 2.0.0
---

# New-Decompiler

## SYNOPSIS

Creates a reusable decompiler for an assembly.

## SYNTAX

```powershell
New-Decompiler [-Path] <string> [-LanguageVersion <LanguageVersion>] [-RemoveDeadStores] [-RemoveDeadCode] [-PDBFilePath <string>] [-DecompilerSettings <DecompilerSettings>] [<CommonParameters>]
```

## DESCRIPTION

Create a decompiler when you want to reuse one assembly with several decompilation commands. Pass the result through their -Decompiler parameter. Use -DecompilerSettings to supply settings from New-DecompilerSetting, or choose a C# language version and cleanup options directly.

## EXAMPLES

### Example 1: Reuse a decompiler

```powershell
$decompiler = New-Decompiler -Path ./Library.dll
Get-DecompiledSource -Path ./Library.dll -TypeName MyLibrary.Service -Decompiler $decompiler
```

Creates a decompiler and uses it to inspect a type.

### Example 2: Choose the output syntax

```powershell
$decompiler = New-Decompiler -Path ./Library.dll -LanguageVersion CSharp10_0
```

Creates a decompiler configured for C# 10 syntax.

### Example 3: Use custom settings

```powershell
$settings = New-DecompilerSetting -AlwaysUseBraces
$decompiler = New-Decompiler -Path ./Library.dll -DecompilerSettings $settings
```

Creates a decompiler with the selected source preferences.

## PARAMETERS

### -DecompilerSettings

Settings from New-DecompilerSetting. Takes precedence over LanguageVersion, RemoveDeadCode, and RemoveDeadStores.

```yaml
Type: DecompilerSettings
Required: False
Position: Named
Accept pipeline input: False
```

### -LanguageVersion

The C# language version to use in decompiled output. Ignored when -DecompilerSettings is supplied.

```yaml
Type: LanguageVersion
Required: False
Position: Named
Accept pipeline input: False
Accepted values: CSharp1, CSharp2, CSharp3, CSharp4, CSharp5, CSharp6, CSharp7, CSharp7_1, CSharp7_2, CSharp7_3, CSharp8_0, CSharp9_0, CSharp10_0, CSharp11_0, CSharp12_0, CSharp13_0, CSharp14_0, CSharp15_0, Preview, Latest
```

### -Path

Accepts an assembly path, file, reflection assembly or type, binary cmdlet/module, or an ISpy result that identifies an assembly file.

```yaml
Type: String
Aliases: PSPath, AssemblyPath, FilePath
Required: True
Position: 0
Accept pipeline input: True (ByValue, ByPropertyName)
```

### -PDBFilePath

A path to an existing PDB file. Debug-symbol loading through this parameter is not currently supported.

```yaml
Type: String
Required: False
Position: Named
Accept pipeline input: False
```

### -RemoveDeadCode

Omit unreachable code. Ignored when -DecompilerSettings is supplied.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -RemoveDeadStores

Omit assignments whose values are never used. Ignored when -DecompilerSettings is supplied.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

## INPUTS

Accepts an assembly path, file, reflection assembly or type, binary cmdlet/module, or an ISpy result that identifies an assembly file.

## OUTPUTS

ICSharpCode.Decompiler.CSharp.CSharpDecompiler. Pass this object to the -Decompiler parameter of a decompilation command.

## NOTES

Create a new instance after replacing the assembly or its dependencies. A supplied decompiler continues to use the version it opened.

## RELATED LINKS

[New-DecompilerSetting](New-DecompilerSetting.md)
[Get-DecompiledSource](Get-DecompiledSource.md)
[Expand-Type](Expand-Type.md)
