---
external help file: ISpy.dll-Help.xml
Module Name: ISpy
online version: https://github.com/trackd/ISpy/blob/main/docs/en-US/Expand-Type.md
schema: 2.0.0
---

# Expand-Type

## SYNOPSIS

Displays source for a .NET type, method, or PowerShell command.

## SYNTAX

```powershell
Expand-Type [[-InputObject] <psobject>] [-MethodName <string>] [-Metadata] [-IncludeXml] [-NoCache] [-Settings <DecompilerSettings>] [-Decompiler <CSharpDecompiler>] [<CommonParameters>]

Expand-Type [-InputType <ISpyTypeInfo>] [-MethodName <string>] [-Metadata] [-IncludeXml] [-NoCache] [-Settings <DecompilerSettings>] [-Decompiler <CSharpDecompiler>] [<CommonParameters>]

Expand-Type [-DecompilationInput <ISpyDecompilationResult>] [-MethodName <string>] [-Metadata] [-IncludeXml] [-NoCache] [-Settings <DecompilerSettings>] [-Decompiler <CSharpDecompiler>] [<CommonParameters>]

Expand-Type -TypeName <string> [-Path <string>] [-MethodName <string>] [-Metadata] [-IncludeXml] [-NoCache] [-Settings <DecompilerSettings>] [-Decompiler <CSharpDecompiler>] [<CommonParameters>]
```

## DESCRIPTION

Pipe a type, method, delegate, or command to Expand-Type to inspect its source. A method group expands its overloads; a type expands the whole type. Use -MethodName to focus on methods with a particular name.

Use -Path and -TypeName to inspect a type in an assembly file. Without -Path, TypeName searches types already loaded in PowerShell. Results from Get-Type, Get-DecompiledSource, and Compare-Assembly can also be piped to this cmdlet. Comparison results use the updated assembly, or the original assembly for a removed declaration.

The default output is concise source text. Add -Metadata to receive an object containing Source, TypeName, MethodNames, and MetadataTokens. For PowerShell functions and scripts, the cmdlet returns their script text.

## EXAMPLES

### Example 1: Inspect method overloads

```powershell
[Math]::Truncate | Expand-Type
```

Displays the source for the Truncate overloads.

### Example 2: Inspect a cmdlet

```powershell
Get-Command Get-ChildItem | Expand-Type
```

Displays the implementation of the cmdlet.

### Example 3: Inspect a type in a library

```powershell
Expand-Type -Path ./Library.dll -TypeName MyLibrary.Service -MethodName Read
```

Displays the Read methods on the selected type.

### Example 4: Keep source and method details

```powershell
$result = [Math]::Round | Expand-Type -Metadata
$result.MethodNames
$result.Source
```

Captures the decompiled source and information about the selected methods.

## PARAMETERS

### -DecompilationInput

A source result from Get-DecompiledSource. Displays its source, or returns the result object when -Metadata is specified.

```yaml
Type: ISpyDecompilationResult
Parameter Sets: DecompilationResult
Required: False
Position: Named
Accept pipeline input: True (ByValue, ByPropertyName)
```

### -Decompiler

A decompiler from New-Decompiler to reuse for this assembly. Uses that instance's settings and standard source formatting.

```yaml
Type: CSharpDecompiler
Required: False
Position: Named
Accept pipeline input: False
```

### -IncludeXml

Include XML documentation comments when documentation is available.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -InputObject

A type, method, method group, delegate, PowerShell command, or type/member change from Compare-Assembly. Collections of method inputs are also accepted.

```yaml
Type: PSObject
Parameter Sets: InputObject
Required: False
Position: 0
Accept pipeline input: True (ByValue)
```

### -InputType

A type result from Get-Type. Pipe it to this cmdlet or supply it explicitly.

```yaml
Type: ISpyTypeInfo
Parameter Sets: TypeInfo
Required: False
Position: Named
Accept pipeline input: True (ByValue, ByPropertyName)
```

### -Metadata

Return an object with source and type/method details instead of displaying source text alone.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -MethodName

Display methods with this name. Matching ignores case. Omit to display the type or all supplied methods.

```yaml
Type: String
Required: False
Position: Named
Accept pipeline input: True (ByPropertyName)
```

### -NoCache

Read and decompile source again instead of reusing a previous result.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -Path

The assembly containing the requested type. Use with -TypeName.

```yaml
Type: String
Aliases: AssemblyPath, PSPath, FilePath
Parameter Sets: Explicit
Required: False
Position: Named
Accept pipeline input: True (ByPropertyName)
```

### -Settings

Settings from New-DecompilerSetting to control C# syntax and formatting. Custom settings use standard decompiler formatting instead of the concise default.

```yaml
Type: DecompilerSettings
Required: False
Position: Named
Accept pipeline input: False
```

### -TypeName

The full type name. With -Path, searches that assembly; otherwise searches loaded types.

```yaml
Type: String
Parameter Sets: Explicit
Required: True
Position: Named
Accept pipeline input: True (ByPropertyName)
```

## INPUTS

Types, reflection methods, method groups, delegates, PowerShell commands, and ISpy type, source, or comparison results.

## OUTPUTS

System.String by default. With -Metadata, managed-code inputs return ISpy.Models.ISpyDecompilationResult with the source in its Source property.

## NOTES

Use Get-DecompiledSource when you want source objects for all types in an assembly. Use Export-DecompiledSource to write source files to a directory.

## RELATED LINKS

[Get-Type](Get-Type.md)
[Get-DecompiledSource](Get-DecompiledSource.md)
[Compare-Assembly](Compare-Assembly.md)
[New-DecompilerSetting](New-DecompilerSetting.md)
