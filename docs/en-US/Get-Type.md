---
external help file: ISpy.dll-Help.xml
Module Name: ISpy
online version: https://github.com/trackd/ISpy/blob/main/docs/en-US/Get-Type.md
schema: 2.0.0
---

# Get-Type

## SYNOPSIS

Finds types in an assembly or among loaded types.

## SYNTAX

```powershell
Get-Type [-Path] <string> [-Namespace <string>] [-NamePattern <string>] [-PublicOnly] [-Typekind <TypeKind[]>] [-IncludeCompilerGenerated] [-Settings <DecompilerSettings>] [-Decompiler <CSharpDecompiler>] [<CommonParameters>]

Get-Type [[-InputObject] <Object>] [-Namespace <string>] [-NamePattern <string>] [-PublicOnly] [-Typekind <TypeKind[]>] [-IncludeCompilerGenerated] [-Settings <DecompilerSettings>] [-Decompiler <CSharpDecompiler>] [<CommonParameters>]

Get-Type [-TypeName] <string> [-Namespace <string>] [-NamePattern <string>] [-PublicOnly] [-Typekind <TypeKind[]>] [-IncludeCompilerGenerated] [-Settings <DecompilerSettings>] [-Decompiler <CSharpDecompiler>] [<CommonParameters>]
```

## DESCRIPTION

List types in a library and filter them by namespace, name, visibility, or kind. Results contain the type name, namespace, kind, base type, and visibility flags, and can be piped to Expand-Type.

Use -Path to search a file, or -TypeName to search loaded types by full or simple name. Piping a runtime type describes that type directly. Other supported assembly inputs list types in the containing assembly.

Non-public types are included unless -PublicOnly is specified. Generated implementation types are hidden unless -IncludeCompilerGenerated is specified.

## EXAMPLES

### Example 1: List public types

```powershell
Get-Type -Path ./Library.dll -PublicOnly
```

Lists the public types in the library.

### Example 2: Find types by name

```powershell
Get-Type -Path ./Library.dll -NamePattern '*Service' -Namespace MyLibrary
```

Finds types whose names end in Service in the selected namespace.

### Example 3: Inspect a loaded type

```powershell
[System.Management.Automation.PSObject] | Get-Type
```

Returns type information for PSObject.

### Example 4: Expand a type found in a file

```powershell
Get-Type -Path ./Library.dll -NamePattern Customer | Expand-Type
```

Finds matching types and displays their source.

## PARAMETERS

### -Decompiler

A decompiler from New-Decompiler to reuse for this assembly.

```yaml
Type: CSharpDecompiler
Required: False
Position: Named
Accept pipeline input: False
```

### -IncludeCompilerGenerated

Include generated implementation types, such as closures and state machines.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -InputObject

A runtime type, assembly path, or supported assembly object. A runtime type describes just that type; assembly inputs list the types defined in the assembly.

```yaml
Type: Object
Parameter Sets: ByInputObject
Required: False
Position: 0
Accept pipeline input: True (ByValue)
```

### -NamePattern

Filter type names using PowerShell wildcards, such as *Service or Customer?.

```yaml
Type: String
Required: False
Position: Named
Accept pipeline input: False
```

### -Namespace

Limit results to this namespace. Matching ignores case.

```yaml
Type: String
Required: False
Position: Named
Accept pipeline input: False
```

### -Path

Accepts an assembly path, file, reflection assembly or type, binary cmdlet/module, or an ISpy result that identifies an assembly file.

```yaml
Type: String
Aliases: AssemblyPath, FullName, FilePath
Parameter Sets: ByPath
Required: True
Position: 0
Accept pipeline input: True (ByPropertyName)
```

### -PublicOnly

Return public types only.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -Settings

Settings from New-DecompilerSetting to control C# syntax and formatting.

```yaml
Type: DecompilerSettings
Required: False
Position: Named
Accept pipeline input: False
```

### -Typekind

Return only the selected kinds, such as Class, Interface, Struct, Enum, or Delegate. Accepts multiple values.

```yaml
Type: TypeKind[]
Required: False
Position: Named
Accept pipeline input: False
```

### -TypeName

A full or simple type name to find among assemblies already loaded in PowerShell.

```yaml
Type: String
Parameter Sets: ByTypeName
Required: True
Position: 0
Accept pipeline input: False
```

## INPUTS

Accepts an assembly path, file, reflection assembly or type, binary cmdlet/module, or an ISpy result that identifies an assembly file. A piped runtime type is described directly.

## OUTPUTS

ISpy.Models.ISpyTypeInfo. Includes FullName, Namespace, Kind, BaseType, visibility flags, and AssemblyPath.

## RELATED LINKS

[Expand-Type](Expand-Type.md)
[Get-AssemblyInfo](Get-AssemblyInfo.md)
