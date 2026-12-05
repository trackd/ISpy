---
external help file: ISpy.dll-Help.xml
Module Name: ISpy
online version: https://github.com/trackd/ISpy/blob/main/docs/en-US/Get-AssemblyInfo.md
schema: 2.0.0
---

# Get-AssemblyInfo

## SYNOPSIS

Shows the name, version, framework, and other details of an assembly.

## SYNTAX

```powershell
Get-AssemblyInfo [[-Path] <string>] [[-TypeName] <string>] [<CommonParameters>]
```

## DESCRIPTION

Read assembly information without decompiling its source. Results include Name, Version, TargetFramework, ProcessorArchitecture, Types (the type count), HasEntryPoint, and FilePath. Use -Path or pipe an assembly object. Use -TypeName to locate the assembly of a loaded type.

## EXAMPLES

### Example 1: Inspect an assembly

```powershell
Get-AssemblyInfo -Path (Join-Path $PSHOME 'System.Linq.dll')
```

Shows assembly details for System.Linq.

### Example 2: Inspect several libraries

```powershell
Get-ChildItem ./lib -Filter *.dll | Get-AssemblyInfo | Select-Object Name, Version, TargetFramework, Types
```

Lists the version, framework, and type count of each library.

### Example 3: Inspect a loaded type's assembly

```powershell
[System.Management.Automation.PSObject] | Get-AssemblyInfo
```

Finds the assembly containing PSObject and shows its details.

## PARAMETERS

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

The name of a loaded type whose assembly should be inspected. Used when -Path is omitted.

```yaml
Type: String
Required: False
Position: 1
Accept pipeline input: False
```

## INPUTS

Accepts an assembly path, file, reflection assembly or type, binary cmdlet/module, or an ISpy result that identifies an assembly file.

## OUTPUTS

ISpy.Models.ISpyAssemblyInfo. One object per assembly.

## RELATED LINKS

[Get-Dependency](Get-Dependency.md)
[Get-Type](Get-Type.md)
