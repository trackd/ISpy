---
external help file: ISpy.dll-Help.xml
Module Name: ISpy
online version: https://github.com/trackd/ISpy/blob/main/docs/en-US/New-DecompilerSetting.md
schema: 2.0.0
---

# New-DecompilerSetting

## SYNOPSIS

Chooses C# syntax and formatting preferences for decompilation.

## SYNTAX

```powershell
New-DecompilerSetting [-LanguageVersion <LanguageVersion>] [-DecompilerFormattingOption <CSharpFormattingOptions>] [<CommonParameters>]
```

## DESCRIPTION

Create reusable settings for Expand-Type, Get-DecompiledSource, Export-DecompiledSource, or New-Decompiler. Choose a language version, enable syntax preferences, and attach formatting options from New-DecompilerFormattingOption.

Options you omit keep their decompiler defaults. To disable a boolean option, pass it explicitly as false, for example -UsingDeclarations:$false. The preferences affect the displayed source, not the assembly being inspected.

## EXAMPLES

### Example 1: Use a source preference

```powershell
$settings = New-DecompilerSetting -AlwaysUseBraces
[Math]::Truncate | Expand-Type -Settings $settings
```

Displays source using the chosen brace preference.

### Example 2: Choose language features

```powershell
$settings = New-DecompilerSetting -LanguageVersion CSharp10_0 -UsingDeclarations:$false
```

Selects C# 10 syntax and omits using directives.

### Example 3: Combine syntax and formatting choices

```powershell
$format = New-DecompilerFormattingOption -IndentationString '  ' -MethodBraceStyle EndOfLine
$settings = New-DecompilerSetting -CSharpFormattingOptions $format
[Math]::Round | Expand-Type -Settings $settings
```

Combines two-space indentation and brace placement in reusable settings.

## PARAMETERS

### -AggressiveInlining

Inline local values more aggressively to simplify the displayed code.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -AggressiveScalarReplacementOfAggregates

Allow more aggressive simplification of temporary composite values.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -AlwaysCastTargetsOfExplicitInterfaceImplementationCalls

Show an explicit interface cast when calling an explicitly implemented interface method.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -AlwaysMoveInitializer

Prefer field initializers over equivalent assignments at the start of constructors.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -AlwaysQualifyMemberReferences

Qualify member references, for example this.Read() instead of Read().

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -AlwaysShowEnumMemberValues

Show a numeric value for every enum member, including consecutive values.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -AlwaysUseBraces

Use braces even for blocks containing a single statement.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -AlwaysUseGlobal

Qualify namespace references with global::.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -AnonymousMethods

Reconstruct anonymous methods and lambdas.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -AnonymousTypes

Use anonymous type syntax where possible.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -ApplyWindowsRuntimeProjections

Present Windows Runtime types using their .NET equivalents.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -ArrayInitializers

Use array initializer syntax. Disabling it can produce code that cannot be recompiled.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -AssumeArrayLengthFitsIntoInt32

Allow array-length conversions to be simplified on the assumption that the length fits in a 32-bit integer.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -AsyncAwait

Reconstruct async methods using async and await.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -AsyncEnumerator

Reconstruct asynchronous iterators. Requires AsyncAwait.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -AsyncUsingAndForEachStatement

Use await using and await foreach where applicable.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -AutoLoadAssemblyReferences

Allow referenced assemblies to be read when needed for decompilation.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -AutomaticEvents

Use field-like event syntax where possible.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -AutomaticProperties

Use auto-property syntax where possible.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -AwaitInCatchFinally

Allow await expressions in catch and finally blocks. Requires AsyncAwait.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -CheckedOperators

Use user-defined checked operator syntax.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -CheckForOverflowUnderflow

Show checked arithmetic where overflow or underflow checks apply.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -CovariantReturns

Use covariant return types in overriding members.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -DecimalConstants

Show decimal constants as numeric literals.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -DecompileMemberBodies

Include method and accessor bodies rather than declarations alone.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -DecompilerFormattingOption

Formatting preferences from New-DecompilerFormattingOption. CSharpFormattingOptions is an alias for this parameter.

```yaml
Type: CSharpFormattingOptions
Aliases: CSharpFormattingOptions
Required: False
Position: Named
Accept pipeline input: False
```

### -Deconstruction

Reconstruct tuple and object deconstruction.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -DefaultLiterals

Use default instead of default(T) where the surrounding code supplies the type.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -DictionaryInitializers

Use dictionary initializer syntax. Requires ObjectOrCollectionInitializers.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -Discards

Use discards for values that are not needed.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -DoWhileStatement

Reconstruct do-while loops.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -Dynamic

Use dynamic types and operations where applicable.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -ExpandMemberDefinitions

Expand member definitions in the displayed code.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -ExpandParamsArguments

Show individual params arguments instead of an explicit argument array.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -ExpandUsingDeclarations

Expand using declarations in the displayed code.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -ExpandXmlDocumentationComments

Expand XML documentation comments when documentation is available.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -ExpressionTrees

Reconstruct expression-tree expressions.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -ExtensionMembers

Use extension-member syntax where supported by the selected C# version.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -ExtensionMethods

Use extension-method call syntax where possible.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -ExtensionMethodsInCollectionInitializers

Allow extension Add methods in collection initializers. Requires ObjectOrCollectionInitializers.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -FieldKeyword

Use the field keyword for backing-field access inside property accessors.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -FileScopedNamespaces

Use file-scoped namespace declarations.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -FirstClassSpanTypes

Use built-in language conversions for Span and ReadOnlySpan where supported.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -FixedBuffers

Reconstruct fixed-size unsafe buffers.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -FoldBraces

Include brace-folding hints for output consumers that support them.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -ForEachStatement

Reconstruct foreach loops.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -ForEachWithGetEnumeratorExtension

Allow extension GetEnumerator methods in foreach loops.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -ForStatement

Reconstruct for loops.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -FunctionPointers

Use delegate* function-pointer syntax instead of IntPtr.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -GetterOnlyAutomaticProperties

Use getter-only auto-properties where possible.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -InitAccessors

Use init accessors for initialization-only properties.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -InlineArrays

Use inline-array syntax and operations where possible.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -IntroduceIncrementAndDecrement

Use ++ and -- instead of equivalent assignments.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -IntroducePrivateProtectedAccessibility

Use private protected accessibility where applicable.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -IntroduceReadonlyAndInModifiers

Use readonly and in modifiers where applicable.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -IntroduceRefModifiersOnStructs

Use ref struct syntax for ref-like structs.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -IntroduceUnmanagedConstraint

Use unmanaged constraints on generic type parameters.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -LambdaOptionalAndParamsParameters

Preserve optional and params parameters on lambdas where supported.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -LanguageVersion

The C# language version to use in decompiled output. Syntax options depend on this selection.

```yaml
Type: LanguageVersion
Required: False
Position: Named
Accept pipeline input: False
Accepted values: CSharp1, CSharp2, CSharp3, CSharp4, CSharp5, CSharp6, CSharp7, CSharp7_1, CSharp7_2, CSharp7_3, CSharp8_0, CSharp9_0, CSharp10_0, CSharp11_0, CSharp12_0, CSharp13_0, CSharp14_0, CSharp15_0, Preview, Latest
```

### -LifetimeAnnotations

Include lifetime annotations where supported.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -LiftNullables

Use nullable operators instead of expanded null-handling code.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -LoadInMemory

Read assemblies into memory. Decompilation commands in this module already do so.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -LocalFunctions

Reconstruct local functions.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -LockStatement

Reconstruct lock statements.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -MakeAssignmentExpressions

Allow assignments within expressions, such as a while condition.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -NamedArguments

Use named arguments where appropriate.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -NativeIntegers

Use nint and nuint syntax for native integer types.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -NonTrailingNamedArguments

Allow named arguments before subsequent positional arguments where supported.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -NullableReferenceTypes

Show nullable reference-type annotations.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -NullPropagation

Use ?. and ?[] for null-conditional operations.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -NumericIntPtr

Treat IntPtr and UIntPtr values as native integers.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -ObjectOrCollectionInitializers

Use object and collection initializer syntax.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -OptionalArguments

Omit arguments that use their optional default values where possible.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -OutVariables

Declare out variables at the call site where possible.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -ParamsCollections

Use params collections where supported.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -PatternBasedFixedStatement

Use pattern-based fixed statements where supported.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -PatternCombinators

Use and, or, and not patterns.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -PatternMatching

Reconstruct pattern-matching expressions.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -QueryExpressions

Use LINQ query syntax where possible.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -Ranges

Use index and range syntax such as ^1 and 1..3.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -ReadOnlyMethods

Use readonly modifiers on applicable struct methods.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -RecordClasses

Reconstruct record classes.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -RecordStructs

Reconstruct record structs.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -RecursivePatternMatching

Use recursive property and positional patterns.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -RefExtensionMethods

Use ref extension methods where applicable.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -RefReadOnlyParameters

Show ref readonly parameter modifiers.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -RelationalPatterns

Use relational patterns such as > 0.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -RemoveDeadCode

Omit unreachable code.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -RemoveDeadStores

Omit assignments whose values are never used.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -RequiredMembers

Show required member modifiers.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -ScopedRef

Show scoped modifiers where applicable.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SeparateLocalVariableDeclarations

Separate local variable declarations from their initial assignments.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -ShowDebugInfo

Include available debug information in the output.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -ShowXmlDocumentation

Include XML documentation comments when documentation is available.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SortCustomAttributes

Sort attributes in the displayed source.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SortSwitchSections

Sort switch sections by label value for more stable output across builds.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SparseIntegerSwitch

Recognize sparse integer switch statements.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -StackAllocInitializers

Use stackalloc initializer syntax.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -StaticLocalFunctions

Mark applicable local functions as static.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -StringConcat

Show string concatenation with + instead of explicit string.Concat calls.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -StringInterpolation

Use interpolated strings where possible.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -StructDefaultConstructorsAndFieldInitializers

Use struct field initializers and parameterless constructors where supported.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SwitchExpressions

Use switch expressions where possible.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SwitchOnReadOnlySpanChar

Use switch statements on character spans where supported.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SwitchStatementOnString

Reconstruct switch statements on strings.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -ThrowExpressions

Use throw expressions where possible.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -ThrowOnAssemblyResolveErrors

Stop decompilation when a required assembly reference cannot be found.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -TupleComparisons

Use tuple comparison syntax where possible.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -TupleConversions

Use implicit conversions between tuples where possible.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -TupleTypes

Use tuple syntax, such as (int, string), instead of explicit ValueTuple types.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -UnsignedRightShift

Use the unsigned right-shift operator >>> where applicable.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -UseDebugSymbols

Use names from debug symbols when symbols are available.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -UseEnhancedUsing

Use enhanced using-statement syntax where possible.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -UseExpressionBodyForCalculatedGetterOnlyProperties

Use expression bodies for simple calculated getter-only properties.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -UseImplicitMethodGroupConversion

Use method groups instead of explicit delegate construction where possible.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -UseLambdaSyntax

Use lambda expressions instead of anonymous-method syntax where possible.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -UseNestedDirectoriesForNamespaces

Use one directory per namespace segment for ILSpy project export. Does not control Export-DecompiledSource.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -UseObjectCreationOfGenericTypeParameter

Use new T() for generic parameters with a new() constraint.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -UsePrimaryConstructorSyntax

Use primary constructor syntax for records.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -UsePrimaryConstructorSyntaxForNonRecordTypes

Use primary constructor syntax for classes and structs.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -UseRefLocalsForAccurateOrderOfEvaluation

Use ref locals when needed to preserve the original order of evaluation.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -UseSdkStyleProjectFormat

Use SDK-style projects for ILSpy project export. Does not control Export-DecompiledSource.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -UsingDeclarations

Include using directives for referenced namespaces.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -UsingStatement

Reconstruct using statements for disposable resources.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -Utf8StringLiterals

Use UTF-8 string literals where applicable.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -WithExpressions

Use with expressions for applicable object copies.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -YieldReturn

Reconstruct iterators using yield return.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

## INPUTS

None.

## OUTPUTS

ICSharpCode.Decompiler.DecompilerSettings. Pass the object to -Settings, or to New-Decompiler -DecompilerSettings.

## RELATED LINKS

[New-DecompilerFormattingOption](New-DecompilerFormattingOption.md)
[Expand-Type](Expand-Type.md)
[New-Decompiler](New-Decompiler.md)
