---
external help file: ISpy.dll-Help.xml
Module Name: ISpy
online version: https://github.com/trackd/ISpy
schema: 2.0.0
---

# Compare-Assembly

## SYNOPSIS

Compares decompiled declarations and metadata between two .NET assemblies.

## SYNTAX

```powershell
Compare-Assembly [-ReferencePath] <String> [-DifferencePath] <String> [-IncludeAll] [-IncludeSource] [-IncludeMetadata] [-AllowNameMismatch] [<CommonParameters>]
```

## DESCRIPTION

Use Test-AssemblyCompatibility for rule-based binary/source compatibility findings and a report suitable for dependency-update validation. Compare-Assembly remains the factual change inventory and optional source diff.

By default, compare the public/protected API in externally visible types. Use IncludeAll to include private and internal declarations and implementation details. Assembly metadata and dependency references are compared in either mode. Each result's PublicOnly property records the effective scope: true by default, false with IncludeAll.

Internal compiler/source-generator artifacts, such as generated regex factories and their public nested helper types, are excluded by default. Renaming those implementation types alone does not produce public API changes. IncludeAll exposes their literal metadata identities without assuming hash/name churn is a semantic change. Public generated contracts such as record members, delegate signatures and auto-properties remain available for comparison.

Both files must have the same simple assembly name (case-insensitive), read from assembly metadata rather than filenames. A mismatch emits AssemblyNameMismatch before reading contracts or decompiling source, and produces no comparison records for that candidate. Use AllowNameMismatch to explicitly compare different libraries. Version, culture and public-key changes remain available for comparison.

Returns one ISpyAssemblyChange for each added, removed or modified declaration, assembly attribute set, assembly identity or dependency reference. Before and After are typed, detached snapshots; null means the entity is absent on that side. Results are ordered by ordinal identity.

By default, the command compares structured metadata without decompiling source or comparing method bodies. Use IncludeSource to opt into decompilation, body changes and unified diffs.

The default table omits the kind prefix (for example F: or M:) from the displayed Identity because EntityKind already supplies that context. The Identity property retains its complete canonical value for pipeline processing, lookup and JSON.

Each result has SchemaVersion (currently 2), enum ChangeKind and EntityKind, Mode, PublicOnly, HasMetadataChanges, HasSourceChanges, Identity, Before, After, Differences, optional SourceDiff and both file paths. Enums are actual .NET enum values in PowerShell; use ConvertTo-Json -EnumsAsStrings when exporting readable JSON. Version fields are System.Version objects. Flags and values retain their boolean and numeric types.

Before and After use the following snapshot types:

- ISpyMemberSnapshot: value/return Type, ordered Parameters, GenericParameters, Accessors, ReturnTypeAttributes, explicit interface implementations, modifiers and typed constants. Parameters include Position, Type, ReferenceKind, Lifetime, IsParams, IsOptional, HasDefaultValue, DefaultValue and Attributes. HasDefaultValue distinguishes an explicit null default from no default.
- ISpyTypeSnapshot: type kind, base types/interfaces, generic constraints, enum underlying type, record/readonly/ref-like flags, attributes, nested type references and a Members dictionary keyed by stable member identity. Member contracts include generated metadata members such as delegate Invoke and record equality methods, even when decompiled C# hides them.
- ISpyTypeReference: name, namespace, full/reflection names, DefinitionIdentity, type kind, nullability, generic arguments, array rank/element type, tuple element names/types and function pointer signature. Assembly captures the defining assembly name, culture and public-key token, including for nested generic arguments and element types. Assembly versions remain separate binding-policy evidence. DefinitionIdentity links a referenced model to its type snapshot identity. RuntimeType exposes the underlying CLR type for dynamic/native-integer annotations and tuple wrappers; source annotations remain on the original reference. Type references do not recursively embed all referenced models.
- ISpyAssemblySnapshot: assembly name/version/culture/key token, or structured assembly/module attributes.
- ISpyReferenceSnapshot: dependency name, version, culture, key/token and flags.

Attribute snapshots preserve the attribute type, constructor identity where available, typed constructor arguments and named arguments. Type-valued arguments become ISpyTypeReference; array arguments retain typed elements. Snapshots contain no live ILSpy entities, reflection handles, open file resources or cyclic object graphs.

Attributes match by type/constructor rather than metadata position. AssemblyMetadataAttribute also uses its Key. Named arguments match by kind/name, while constructor arguments remain positional. Exact repeated instances match first; ambiguous unmatched repeats remain additions/removals. Snapshots retain their original ordering. With IncludeMetadata, a moved matched entry supplies BeforePath and AfterPath pointers for the corresponding snapshots. Path refers to the after location for additions/modifications and the before location for removals. Ordering alone is not a metadata change; IncludeSource can still expose a textual source-order change.

Differences contains ISpyDifference objects with enum ChangeKind, EntityKind and Change; a metadata-derived FullName; a typed DeclaringType; typed Before/After values; and an optional typed Target. Declaration targets use their qualified signature without documentation prefixes or snapshot collection names. Parameter targets expose Name and Position; attribute targets expose the attribute Type and constructor identity, plus named argument Name/Kind or constructor Position and nested array ElementIndices. Generic parameter targets expose Name and Position. These fields come from the ILSpy metadata snapshots carried through traversal, not from parsing pointers. Change categories include Declaration, Type, Accessibility, Optionality, DefaultValue, Nullability, Modifiers, Attributes, Constraints and Source. Other explicitly denotes metadata not classified by a more specific category. A type aggregates member contracts but omits their source bodies.

Declarations are matched using documentation identities, including parameter types and generic arity. A parameter signature change is a removal and an addition; a return type or body change is a modification. Type contracts and member changes are reported separately: a property type change produces both a property result and a type result showing the model shape change. Nested types, fields, constants, properties, events, enums and delegates are included. Each pipeline input is compared independently against the original reference snapshot.

Both files are read through ILSpy rather than loaded for execution. The same decompiler settings are used on both sides, with debug symbols and XML documentation disabled. Source and SourceDiff are null unless IncludeSource is present. Requesting source preserves the metadata inventory, including generated members and IncludeAll implementation types hidden by decompiled C#; their Source can remain null. Mode is MetadataOnly by default and MetadataAndSource when IncludeSource is enabled. Missing dependencies or declarations that cannot be identified produce AssemblyComparisonFailed rather than an incomplete success result for that input.

With IncludeSource, terminal formatting shows git-style unified diffs: --- and +++ headers, @@ line ranges, unchanged context, - removed lines and + added lines. Objects retain all typed metadata. SourceDiff exposes UnifiedDiff plus typed Hunks and Lines, including old/new line numbers and enum line kinds. Headers use a/b declaration identities and /dev/null for added or removed declarations. These are diffs of normalized decompiled snippets, not patches to the original C# files. Line endings are normalized and each snippet line is rendered with a newline. Three unchanged context lines surround each change; separated edits produce separate hunks. To bound memory on very dissimilar large snippets, the diff may use a larger replacement block; IsCoarse identifies that fallback. Metadata-only changes with identical declaration source have no SourceDiff.

This compares decompiled C# and selected assembly metadata, not every byte or every metadata table. Compiler reconstruction can hide changes to generated implementation details. Resources, native code, PDBs, file layout, signing data and binary equivalence are outside its scope. Changes are observations, not compatibility verdicts: an added overload can affect source compatibility, and an unchanged declaration does not prove behavioral equivalence. Compare both versions with the same ISpy/ILSpy version and make dependencies available alongside each file.

## EXAMPLES

Member snapshots display as concise signatures when nested in a difference, rather than dumping every metadata field. This changes presentation only: Before/After and JSON keep the typed metadata. Identity is the stable declaration key; DeclaringType is the owner, and a member's Type is its return/value type. Type results include aggregate member contracts, so their /Members differences can repeat changes also emitted as individual member results. Use Test-AssemblyCompatibility for consumer-focused findings that analyze each member independently rather than repeating the enclosing type's member changes.

The difference table shows ChangeKind, EntityKind, Change, Before, After and FullName. Default objects and JSON have no pointer fields. IncludeMetadata returns ISpyDetailedDifference objects with Path and optional BeforePath/AfterPath, preserving exact diagnostic navigation. Paths are JSON Pointers relative to the owning result snapshot; the empty path denotes a whole declaration. These are diagnostics, not identities. The same declaration has the same semantic FullName and target when seen in a type aggregate or an individual member result.

### Example 1: Inspect library upgrade changes

```powershell
PS C:\> $changes = Compare-Assembly ./old/Library.dll ./new/Library.dll -IncludeSource
PS C:\> $changes | Format-Table ChangeKind, EntityKind, Identity
PS C:\> $method = $changes | Where-Object Identity -EQ 'M:MyLibrary.Calculator.Calculate(System.Int32)'
PS C:\> $method.Differences | Format-Table EntityKind, Change, Before, After, FullName
PS C:\> $method.After.Parameters[0].Type.FullName
PS C:\> $method.After.Source
```

Shows property-level differences, a parameter's structured type and supporting decompiled source.

### Example 2: Compare several builds with a baseline

```powershell
PS C:\> Get-ChildItem ./builds/*/Library.dll | Compare-Assembly -ReferencePath ./baseline/Library.dll
```

Compares each build against the baseline. DifferencePath identifies the build in each result.

### Example 3: Export structured upgrade evidence

```powershell
PS C:\> $changes = @(Compare-Assembly ./old/Library.dll ./new/Library.dll -ErrorAction Stop)
PS C:\> ConvertTo-Json -InputObject $changes -Depth 50 -EnumsAsStrings -WarningAction Stop | Set-Content ./changes.json
```

Preserves typed contracts, model shapes, enum names and property paths for developer and AI tooling. InputObject ensures the JSON root stays an array for zero, one or multiple changes; increase Depth if PowerShell reports truncation on an unusually deep generic type.

### Example 4: Decompile only changes requiring closer inspection

```powershell
PS C:\> $changes = @(Compare-Assembly ./old/Library.dll ./new/Library.dll -ErrorAction Stop)
PS C:\> $changes | Where-Object Identity -EQ 'P:MyLibrary.Customer.Name' | Expand-Type
```

Expands the changed property directly from the newer assembly without loading it for execution. Removed declarations are expanded from the reference assembly. A type result expands the whole type rather than only its header.

### Example 5: Review unified source diffs

```powershell
PS C:\> Compare-Assembly ./old/Library.dll ./new/Library.dll -IncludeSource
```

Displays each changed declaration with familiar diff headers and line changes, for example:

```diff
--- a/M:MyLibrary.Calculator.Calculate(System.Int32)
+++ b/M:MyLibrary.Calculator.Calculate(System.Int32)
@@ -1,4 +1,4 @@
 public int Calculate (int value)
 {
-    return value + 1;
+    return value + 2;
 }
```

Capture the results to inspect SourceDiff.Hunks programmatically or export SourceDiff.UnifiedDiff as plain text. Formatting does not replace the typed result objects.

## PARAMETERS

### -IncludeMetadata

Include exact diagnostic Path, BeforePath and AfterPath fields on differences. Default differences expose semantic metadata targets and contain no pointer fields. Full before/after declaration snapshots are available in either mode.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -AllowNameMismatch

Allow different simple assembly names. By default, mismatched names emit an AssemblyNameMismatch error before contract analysis; the pipeline can continue to later candidates. Use ErrorAction Stop to terminate on a mismatch.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -IncludeSource

Include decompiled source and method-body changes in addition to structured metadata. Changed declarations include SourceDiff with unified text and typed hunks/lines. Terminal output renders the source diffs automatically. Omit this switch for metadata-only comparisons; Source and SourceDiff then remain null. IncludeSource:$false explicitly selects the metadata default. Type/member metadata remains available in either mode.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -ReferencePath

Original assembly file. Accepts a path, FileInfo, Assembly, Type, MemberInfo, reflection Module, binary CmdletInfo, binary PSModuleInfo or ISpy result that identifies a file.

```yaml
Type: String
Required: True
Position: 0
Accept pipeline input: False
```

### -DifferencePath

New assembly file. Accepts the same input types as ReferencePath and property records containing AssemblyPath, FilePath, Path, PSPath or FullName.

```yaml
Type: String
Aliases: Path, AssemblyPath, FilePath, FullName, PSPath
Required: True
Position: 1
Accept pipeline input: True (ByValue, ByPropertyName)
```

### -IncludeAll

Include private and internal declarations in addition to public, protected and protected internal declarations. By default, only declarations in externally visible types are included. IncludeAll:$false explicitly selects the default public/protected scope. Assembly metadata and dependencies are compared in both modes. This is a visibility filter, not an API compatibility analysis.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

## INPUTS

System.String, System.IO.FileInfo, System.Reflection.Assembly, System.Type, System.Reflection.MemberInfo, System.Reflection.Module, System.Management.Automation.CmdletInfo, System.Management.Automation.PSModuleInfo, ISpy.Models.ISpyTypeInfo, ISpy.Models.ISpyAssemblyInfo, ISpy.Models.ISpyDecompilationResult

## OUTPUTS

ISpy.Models.ISpyAssemblyChange

## NOTES

Unchanged inputs emit no records. Resolve errors with -ErrorAction Stop when collecting reports so a failed comparison cannot be mistaken for an unchanged assembly.

## RELATED LINKS

[Get-Type](Get-Type.md)
[Get-DecompiledSource](Get-DecompiledSource.md)
