# ISpy

Inspect .NET libraries from PowerShell: view C# source, find types, list references, and review library upgrades.

ISpy pairs with [TextMate](https://github.com/trackd/TextMate), my PowerShell module for syntax highlighting. Use them together to read decompiled C# with highlighting:

```powershell
[Math]::Truncate | Expand-Type | Format-TextMate
```

## Install

```powershell
Install-Module ISpy
Import-Module ISpy
```

Requires PowerShell 7.6 or newer, or Windows PowerShell 5.1.

## Inspect source

Pipe a method group, type, or cmdlet to `Expand-Type`:

```powershell
[Math]::Truncate | Expand-Type
Get-Command Get-ChildItem | Expand-Type
[System.Management.Automation.PSObject] | Expand-Type
```

To inspect a library file, find a type and expand it:

```powershell
Get-Type -Path ./Library.dll -NamePattern '*Service' | Expand-Type
Expand-Type -Path ./Library.dll -TypeName MyLibrary.Service -MethodName Read
```

Use `-Metadata` to capture an object with source and method details:

```powershell
$result = [Math]::Round | Expand-Type -Metadata
$result.MethodNames
$result.Source
```

## Review a library upgrade

Compare public and protected APIs between two versions of the same library:

```powershell
$changes = Compare-Assembly ./old/Library.dll ./new/Library.dll
$changes
$changes.Differences
```

Add `-IncludeSource` for method-body changes and git-style source diffs. Add `-IncludeAll` to inspect private and internal declarations. Generated implementation types are excluded from the default public API view.

For a compatibility assessment, use `Test-AssemblyCompatibility`:

```powershell
$report = Test-AssemblyCompatibility ./old/Library.dll ./new/Library.dll -ErrorAction Stop
$report.Findings
$report.Findings.Changes
```

`HasBreakingChanges` identifies detected breaking changes. `RequiresReview` identifies changes needing closer inspection. Neither result replaces testing your application. Compare assemblies built for the same target framework and keep their required dependencies available.

You can use the report in a dependency-update job:

```powershell
$report = Test-AssemblyCompatibility ./old/Library.dll ./new/Library.dll -ErrorAction Stop
$report | ConvertTo-Json -Depth 50 -EnumsAsStrings | Set-Content ./compatibility.json
if ($report.HasBreakingChanges -or $report.RequiresReview) {
    throw 'Library update needs review. See compatibility.json.'
}
```

## List assembly details and references

```powershell
Get-Item ./Library.dll | Get-AssemblyInfo
Get-Item ./Library.dll | Get-Dependency
Get-Module ISpy | Get-Type -PublicOnly
```

Assembly commands also accept reflection assemblies, types, binary cmdlets/modules, and ISpy results that identify an assembly file. `Get-Dependency` lists declared references; those dependencies do not need to be installed.

## Save source

```powershell
Get-DecompiledSource ./Library.dll -TypeName MyLibrary.Service |
    Select-Object -ExpandProperty Source |
    Set-Content ./Service.cs

Export-DecompiledSource ./Library.dll ./source -CreateNamespaceDirectories
```

## Choose source formatting

```powershell
# Settings and formatting
$formatSplat = @{
    # Stroustrup-ish formatting
    ClassBraceStyle              = 'EndOfLine'
    IndentationString            = '  '
    MethodBraceStyle             = 'EndOfLine'
    NewLineAferIndexerOpenBracket = 'NewLine'
    StatementBraceStyle          = 'EndOfLine'
    ChainedMethodCallWrapping    = 'WrapAlways'
    InterfaceBraceStyle          = 'EndOfLine'
    StructBraceStyle             = 'EndOfLine'
    EnumBraceStyle               = 'EndOfLine'
    ConstructorBraceStyle        = 'EndOfLine'
}
$options = @{
    FileScopedNamespaces    = $true
    AlwaysUseBraces         = $true
    CSharpFormattingOptions = New-DecompilerFormattingOption @formatSplat
}
$settings = New-DecompilerSetting @options
[System.Console]::Write | Expand-Type -Settings $settings
```

Custom settings use standard decompiler formatting instead of the concise `Expand-Type` default. To use the decompiler's defaults without further customization:

```powershell
[System.Console]::Write | Expand-Type -Settings (New-DecompilerSetting)

# Add this to your profile to use these settings for every Expand-Type call.
$PSDefaultParameterValues['Expand-Type:Settings'] = New-DecompilerSetting
```

For syntax highlighting, optionally pipe source text to `Format-TextMate` from [TextMate](https://github.com/trackd/TextMate).

## Command help

Use `Get-Help <command> -Examples` for workflows or `Get-Help <command> -Full` for parameters.

| Command | Purpose |
| --- | --- |
| [Compare-Assembly](docs/en-US/Compare-Assembly.md) | Show API and optional source changes |
| [Test-AssemblyCompatibility](docs/en-US/Test-AssemblyCompatibility.md) | Assess an update for breaking changes |
| [Expand-Type](docs/en-US/Expand-Type.md) | Inspect source for types, methods, and commands |
| [Get-Type](docs/en-US/Get-Type.md) | Find and filter types |
| [Get-AssemblyInfo](docs/en-US/Get-AssemblyInfo.md) | Show version, framework, and assembly details |
| [Get-Dependency](docs/en-US/Get-Dependency.md) | List declared assembly references |
| [Get-DecompiledSource](docs/en-US/Get-DecompiledSource.md) | Return source objects for types |
| [Export-DecompiledSource](docs/en-US/Export-DecompiledSource.md) | Write C# files to a directory |
| [New-DecompilerSetting](docs/en-US/New-DecompilerSetting.md) | Choose syntax preferences |
| [New-DecompilerFormattingOption](docs/en-US/New-DecompilerFormattingOption.md) | Choose indentation, spacing, and layout |
| [New-Decompiler](docs/en-US/New-Decompiler.md) | Create a reusable decompiler |

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md) for building, testing, and maintaining ISpy.

## License

[MIT](LICENSE). Decompilation uses [ILSpy](https://github.com/icsharpcode/ILSpy).
