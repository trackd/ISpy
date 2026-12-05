# ISpy

A PowerShell module for decompiling .NET assemblies using the ILSpy decompiler engine.  

## Overview

ISpy module provides comprehensive cmdlets to decompile .NET assemblies into readable C# source code.  
Built on top of the ICSharpCode.Decompiler library (the engine behind ILSpy), it offers a powerful command-line interface for .NET assembly analysis and decompilation tasks.  

### Key Features

- **Complete Assembly Decompilation**: Decompile entire .NET assemblies to organized C# source code
- **Targeted Type Analysis**: Focus on specific types, methods, or namespaces  
- **Cross-Platform Support**: Works with .NET Framework, .NET Core, and .NET 5+ assemblies
- **Flexible Output Options**: Console output, single files, or organized directory structures
- **Advanced Search Capabilities**: Find types and methods across multiple assemblies
- **Pipeline Integration**: Full PowerShell pipeline support for batch operations
- **Dependency Analysis**: Analyze assembly dependencies and relationships
- **Syntax highlighting**: PowerShell Module [TextMate](https://github.com/trackd/TextMate), pipe `Expand-Type` output to `Format-TextMate`

## Installation

```powershell
Install-Module ISpy
```

### Prerequisites

- **PowerShell**: 7.6
- **Windows Powershell**: 5.1

### Building from Source

1. Clone this repository
2. Open a terminal in the project directory
3. Build the project:

```powershell
& .\build.ps1
```

1. Import the module:

```powershell
Import-Module .\output\ISpy.psd1
```

Build dependency minimums are defined in `requirements.psd1`. `./build.ps1` builds both targets,
generates help and runs tests; `./build.ps1 -Task Package` packs the validated output.
PowerShell 7.6's PSResourceGet accepts newer installed versions and restores missing minimums into `.tools/Modules`,
preferring `https://pwsh.gallery/index.json` with PSGallery as the fallback.
Builds import the resolved module paths in a separate PowerShell process.
Test results are retained in `artifacts/test-results` and packages in `artifacts/packages`.

GitHub Actions runs build/tests on Windows, Linux and macOS for pushes and pull requests,
including a Windows PowerShell 5.1 compatibility check on Windows. The manual **Release minor**
workflow increments the minor version; **Release bugfix (+1 build)** increments the third component.
Both select a version above the manifest and stable gallery versions, validate first, then commit
the version, publish the package and create a GitHub release. Configure `PSGALLERY_API_KEY` and
allow the release job to push the version commit to the default branch before dispatching.

## Cmdlets

This module exposes the following cmdlets for assembly analysis and decompilation:

| Cmdlet | Purpose |
| -------- | --------- |
| [Compare-Assembly](docs/en-US/Compare-Assembly.md) | Compare member declarations, method bodies, assembly metadata and dependency references |
| [Expand-Type](docs/en-US/Expand-Type.md) | Decompile specific methods or show type source (interactive) |
| [Export-DecompiledSource](docs/en-US/Export-DecompiledSource.md) | Export decompiled types to files with namespace organization |
| [Get-AssemblyInfo](docs/en-US/Get-AssemblyInfo.md) | Assembly metadata and information |
| [Get-DecompiledSource](docs/en-US/Get-DecompiledSource.md) | Decompile types (returns an object per type) |
| [Get-Dependency](docs/en-US/Get-Dependency.md) | Assembly dependency mapping |
| [Get-Type](docs/en-US/Get-Type.md) | List and filter types within assemblies |
| [New-Decompiler](docs/en-US/New-Decompiler.md) | Create configured `CSharpDecompiler` instances |
| [New-DecompilerSetting](docs/en-US/New-DecompilerSetting.md) | Creates a configurable `DecompilerSettings` |
| [New-DecompilerFormattingOption](docs/en-US/New-DecompilerFormattingOption.md) | Creates a configurable `CSharpFormattingOptions` |
| [Test-AssemblyCompatibility](docs/en-US/Test-AssemblyCompatibility.md) | Assess public API changes for dependency-upgrade validation |

## Examples

`Expand-Type` reuses default decompiled source in a bounded cache for repeated interactive calls.
It checks the assembly and resolved dependencies for changes before reuse. Use `-NoCache` to
decompile afresh; custom settings, supplied decompilers and XML documentation bypass this cache.

### Inspect a library upgrade

For a dependency-update gate, assess metadata rules and export typed evidence:

```powershell
$report = Test-AssemblyCompatibility ./old/Library.dll ./new/Library.dll -ErrorAction Stop
$report.Findings | Select-Object Severity, Impact, RuleId, Identity, Message
$report.Findings.Changes | Format-Table Subject, Before, After
ConvertTo-Json -InputObject $report -Depth 50 -EnumsAsStrings | Set-Content ./compatibility.json
if ($report.HasBreakingChanges -or $report.RequiresReview) { throw 'Library update requires review.' }
```

Compare matching framework assets from both package versions. The report distinguishes detected
binary/source breaks from changes needing review; it does not prove behavioral or serialization compatibility.
Findings default to focused typed changes. Use `-IncludeMetadata` for complete snapshots/evidence,
or `-IncludeInformation` for routine version/addition findings. The report schema is version 2.
Use `Compare-Assembly` for the underlying inventory and source diffs:

```powershell
$changes = Compare-Assembly ./old/Library.dll ./new/Library.dll -IncludeSource
$changes
$changes | Where-Object Identity -Like '*Calculate*' | ForEach-Object Differences | Format-Table EntityKind, Change, Before, After, FullName
```

Results contain typed before/after snapshots, enum change kinds, stable declaration identities, and property-level
differences with typed old/new values. Method snapshots expose parameter types, optional/default values, ref/out/params,
return types, nullability and generic constraints. Type snapshots include complete member contracts keyed by identity,
including properties, accessors, fields and attributes. Metadata is the default. With `-IncludeSource`, decompiled C#
is available in each snapshot's `Source` property and `SourceDiff` contains unified diff text plus typed hunks/lines.
Terminal output renders familiar `---`/`+++` headers, `@@` ranges and `+`/`-` line changes automatically.
The structured `SourceDiff.Hunks` remain available to tools; `SourceDiff.UnifiedDiff` provides plain diff text for export.

For developer tools and AI upgrade reviews, compare the public metadata contract without decompiling bodies:

```powershell
$changes = @(Compare-Assembly ./old/Library.dll ./new/Library.dll -ErrorAction Stop)
$model = $changes | Where-Object Identity -EQ 'T:MyLibrary.Customer'
$model.After.Members['P:MyLibrary.Customer.Name'].Type
ConvertTo-Json -InputObject $changes -Depth 50 -EnumsAsStrings | Set-Content ./changes.json
$changes | Where-Object Identity -EQ 'P:MyLibrary.Customer.Name' | Expand-Type
```

`SchemaVersion`, comparison mode and visibility scope accompany every result. `Differences` exposes metadata-based enums, qualified names and typed targets. Add `-IncludeMetadata` for diagnostic JSON Pointer
paths into the before/after snapshots, so consumers can process changes without parsing C# or display text.
`HasMetadataChanges` and `HasSourceChanges` distinguish contract metadata from source changes. This compares selected
metadata and optional decompiled C#; it does not prove binary equivalence or classify compatibility.
See [comparison schema and scope](docs/en-US/Compare-Assembly.md).

### Pipe runtime objects to assembly commands

```powershell
[System.Web.HttpUtility].Assembly | Get-AssemblyInfo
[System.Web.HttpUtility] | Get-Dependency
Get-Command Get-Item | New-Decompiler
Get-Module ISpy | Get-Type
```

Assembly path parameters accept strings, `FileInfo`, reflection assemblies, types, members and modules,
binary cmdlets (including resolved aliases), binary PowerShell modules, and ISpy assembly/type/source results.
Records with `AssemblyPath`, `FilePath`, `Path`, `PSPath` or `FullName` are also supported.
Assembly commands operate on the containing assembly; select a specific type with `-TypeName` or `-TypeNames`.
`Get-Type` retains its existing behavior of describing a piped runtime `Type` directly.
Assemblies without a file location and script modules cannot be analyzed as assembly files.

### Expand just one method (small, focused output)

```powershell
[Math]::Truncate | Expand-Type
```

### Expand a PowerShell cmdlet

```powershell
Get-Command Get-ChildItem | Expand-Type
```

### Quick Start: list a few types

```powershell
Get-Item (Get-Module ISpy).Path | Get-Type
```

### Find types by name pattern

```powershell
Get-Type -Path (Join-Path $PSHOME 'System.Console.dll') -NamePattern "*Console*" 
```

### Show assembly metadata

```powershell
Get-AssemblyInfo -Path (Join-Path $PSHOME 'System.Console.dll')
```

### Show external dependencies

```powershell
Get-Item (Get-Module ISpy).Path | Get-Dependency -ExternalOnly
```

### Preview one type's decompiled source object

```powershell
Get-DecompiledSource -Path (Join-Path $PSHOME 'System.Console.dll') | Select-Object -First 1
```

### Change to Default Formatting

```powershell
[System.Console]::Write | Expand-Type -Settings (New-DecompilerSetting)
# also possible to add this to your $profile
$PSDefaultParameterValues['Expand-Type:Settings'] = New-DecompilerSetting
```

### Custom decompilersettings / formatting

```powershell
# settings + formatting
$formatSplat = @{
    # Stroustrup-ish formatting
    ClassBraceStyle               = 'EndOfLine'
    IndentationString             = '  '
    MethodBraceStyle              = 'EndOfLine'
    NewLineAferIndexerOpenBracket = 'NewLine'
    StatementBraceStyle           = 'EndOfLine'
    ChainedMethodCallWrapping     = 'WrapAlways'
    InterfaceBraceStyle           = 'EndOfLine'
    StructBraceStyle              = 'EndOfLine'
    EnumBraceStyle                = 'EndOfLine'
    ConstructorBraceStyle         = 'EndOfLine'
}
$options = @{
    FileScopedNamespaces    = $true
    AlwaysUseBraces         = $true
    CSharpFormattingOptions = New-DecompilerFormattingOption @formatSplat
}
$Settings = New-DecompilerSetting @options
[System.Console]::Write | Expand-Type -Settings $Settings
```


see  `docs/en-US/` for more examples.

## Development

The project targets `netstandard2.0` and `net10.0` with C# 14. The netstandard build uses
[PolySharp](https://www.nuget.org/packages/PolySharp) as a private source generator for compiler polyfills,
including ranges, init-only members and nullable attributes. It adds no runtime DLL. Shared text processing
uses spans and memory slices from the existing runtime dependencies; APIs that require newer runtimes
retain target-specific implementations.

Target assemblies are prefetched into memory. Decompiler settings are cloned before applying this loading policy; caller-owned settings are preserved.

### Project Structure

```text
ISpy/
├── src/                    # Source code
│   ├── Cmdlets/            # PowerShell cmdlet implementations
│   ├── Models/             # Data transfer objects
│   └── Utilities/          # Helper classes
├── tests/                  # Pester test suite
├── docs/en-US/             # PowerShell help documentation
├── output/                 # Built module package
└── build.ps1               # Build script
```

## Contributing

1. Fork the repository
2. Create a feature branch
3. Add tests for new functionality
4. Update documentation as needed
5. Submit a pull request

## License

This project follows the same license terms as the ISpy project it's based on.  

## Libraries

- [ILSpy](https://github.com/icsharpcode/ILSpy)

---

**Note**: This module is designed for legitimate reverse engineering, learning, and analysis purposes. Please respect intellectual property rights and licensing terms when decompiling third-party assemblies.
