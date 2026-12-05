---
external help file: ISpy.dll-Help.xml
Module Name: ISpy
online version: https://github.com/trackd/ISpy/blob/main/docs/en-US/New-DecompilerFormattingOption.md
schema: 2.0.0
---

# New-DecompilerFormattingOption

## SYNOPSIS

Chooses indentation, spacing, braces, and line wrapping for C# source.

## SYNTAX

```powershell
New-DecompilerFormattingOption [<CommonParameters>]
```

## DESCRIPTION

Create a formatting profile and pass it to New-DecompilerSetting -CSharpFormattingOptions. Use that settings object with a decompilation command.

Choose indentation text, brace placement, whitespace, and wrapping preferences. Options you omit keep their defaults. For boolean options, use an explicit false value to disable a preference, for example -IndentSwitchBody:$false.

## EXAMPLES

### Example 1: Choose indentation and braces

```powershell
$format = New-DecompilerFormattingOption -IndentationString '  ' -MethodBraceStyle EndOfLine
```

Creates a profile with two-space indentation and method braces on the same line.

### Example 2: Use the profile

```powershell
$format = New-DecompilerFormattingOption -IndentSwitchBody -SpaceBeforeMethodCallParentheses:$false
$settings = New-DecompilerSetting -CSharpFormattingOptions $format
[Math]::Truncate | Expand-Type -Settings $settings
```

Applies the formatting choices to decompiled source.

## PARAMETERS

### -AlignElseInIfStatements

Align else clauses with their matching if statements.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -AlignEmbeddedStatements

Align embedded statements.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -AlignToFirstIndexerArgument

Align wrapped indexer arguments with the first argument.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -AlignToFirstIndexerDeclarationParameter

Align wrapped indexer parameters with the first parameter.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -AlignToFirstMethodCallArgument

Align wrapped method-call arguments with the first argument.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -AlignToFirstMethodDeclarationParameter

Align wrapped method parameters with the first parameter.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -AlignToMemberReferenceDot

Align wrapped member access at the dot.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -AllowEventAddBlockInline

Allow short event add accessors on one line.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -AllowEventRemoveBlockInline

Allow short event remove accessors on one line.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -AllowIfBlockInline

Allow short if blocks on one line.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -AllowOneLinedArrayInitialziers

Allow array initializers on one line.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -AnonymousMethodBraceStyle

Choose opening-brace placement for anonymous methods.

```yaml
Type: BraceStyle
Required: False
Position: Named
Accept pipeline input: False
Accepted values: EndOfLine, EndOfLineWithoutSpace, NextLine, NextLineShifted, NextLineShifted2, BannerStyle
```

### -ArrayInitializerBraceStyle

Choose opening-brace placement for array initializers.

```yaml
Type: BraceStyle
Required: False
Position: Named
Accept pipeline input: False
Accepted values: EndOfLine, EndOfLineWithoutSpace, NextLine, NextLineShifted, NextLineShifted2, BannerStyle
```

### -ArrayInitializerWrapping

Choose when array initializers wrap onto multiple lines.

```yaml
Type: Wrapping
Required: False
Position: Named
Accept pipeline input: False
Accepted values: DoNotWrap, WrapAlways, WrapIfTooLong
```

### -AutoPropertyFormatting

Choose single-line or multiline formatting for auto-properties.

```yaml
Type: PropertyFormatting
Required: False
Position: Named
Accept pipeline input: False
Accepted values: SingleLine, MultipleLines
```

### -CatchNewLinePlacement

Choose whether catch starts on a new line.

```yaml
Type: NewLinePlacement
Required: False
Position: Named
Accept pipeline input: False
Accepted values: DoNotCare, NewLine, SameLine
```

### -ChainedMethodCallWrapping

Choose when chained method calls wrap onto multiple lines.

```yaml
Type: Wrapping
Required: False
Position: Named
Accept pipeline input: False
Accepted values: DoNotWrap, WrapAlways, WrapIfTooLong
```

### -ClassBraceStyle

Choose opening-brace placement for classes.

```yaml
Type: BraceStyle
Required: False
Position: Named
Accept pipeline input: False
Accepted values: EndOfLine, EndOfLineWithoutSpace, NextLine, NextLineShifted, NextLineShifted2, BannerStyle
```

### -ConstructorBraceStyle

Choose opening-brace placement for constructors.

```yaml
Type: BraceStyle
Required: False
Position: Named
Accept pipeline input: False
Accepted values: EndOfLine, EndOfLineWithoutSpace, NextLine, NextLineShifted, NextLineShifted2, BannerStyle
```

### -DestructorBraceStyle

Choose opening-brace placement for destructors.

```yaml
Type: BraceStyle
Required: False
Position: Named
Accept pipeline input: False
Accepted values: EndOfLine, EndOfLineWithoutSpace, NextLine, NextLineShifted, NextLineShifted2, BannerStyle
```

### -ElseIfNewLinePlacement

Choose whether elseif starts on a new line.

```yaml
Type: NewLinePlacement
Required: False
Position: Named
Accept pipeline input: False
Accepted values: DoNotCare, NewLine, SameLine
```

### -ElseNewLinePlacement

Choose whether else starts on a new line.

```yaml
Type: NewLinePlacement
Required: False
Position: Named
Accept pipeline input: False
Accepted values: DoNotCare, NewLine, SameLine
```

### -EmbeddedStatementPlacement

Choose whether embedded statements stay on the same line or move to the next line.

```yaml
Type: NewLinePlacement
Required: False
Position: Named
Accept pipeline input: False
Accepted values: DoNotCare, NewLine, SameLine
```

### -EmptyLineFormatting

Choose how whitespace is written on empty lines.

```yaml
Type: EmptyLineFormatting
Required: False
Position: Named
Accept pipeline input: False
Accepted values: DoNotChange, Indent, DoNotIndent
```

### -EnumBraceStyle

Choose opening-brace placement for enums.

```yaml
Type: BraceStyle
Required: False
Position: Named
Accept pipeline input: False
Accepted values: EndOfLine, EndOfLineWithoutSpace, NextLine, NextLineShifted, NextLineShifted2, BannerStyle
```

### -EventAddBraceStyle

Choose opening-brace placement for event add accessors.

```yaml
Type: BraceStyle
Required: False
Position: Named
Accept pipeline input: False
Accepted values: EndOfLine, EndOfLineWithoutSpace, NextLine, NextLineShifted, NextLineShifted2, BannerStyle
```

### -EventBraceStyle

Choose opening-brace placement for events.

```yaml
Type: BraceStyle
Required: False
Position: Named
Accept pipeline input: False
Accepted values: EndOfLine, EndOfLineWithoutSpace, NextLine, NextLineShifted, NextLineShifted2, BannerStyle
```

### -EventRemoveBraceStyle

Choose opening-brace placement for event remove accessors.

```yaml
Type: BraceStyle
Required: False
Position: Named
Accept pipeline input: False
Accepted values: EndOfLine, EndOfLineWithoutSpace, NextLine, NextLineShifted, NextLineShifted2, BannerStyle
```

### -FinallyNewLinePlacement

Choose whether finally starts on a new line.

```yaml
Type: NewLinePlacement
Required: False
Position: Named
Accept pipeline input: False
Accepted values: DoNotCare, NewLine, SameLine
```

### -IndentationString

The text used for one indentation level, for example two spaces or a tab.

```yaml
Type: String
Required: False
Position: Named
Accept pipeline input: False
```

### -IndentBlocks

Indent blocks.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -IndentBlocksInsideExpressions

Indent blocks inside expressions.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -IndentBreakStatements

Indent break statements.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -IndentCaseBody

Indent case bodies.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -IndentClassBody

Indent class bodies.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -IndentEnumBody

Indent enum bodies.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -IndentEventBody

Indent event bodies.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -IndentInterfaceBody

Indent interface bodies.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -IndentMethodBody

Indent method bodies.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -IndentNamespaceBody

Indent namespace bodies.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -IndentPreprocessorDirectives

Indent preprocessor directives.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -IndentPropertyBody

Indent property bodies.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -IndentStructBody

Indent struct bodies.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -IndentSwitchBody

Indent switch bodies.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -IndexerArgumentWrapping

Choose when indexer arguments wrap onto multiple lines.

```yaml
Type: Wrapping
Required: False
Position: Named
Accept pipeline input: False
Accepted values: DoNotWrap, WrapAlways, WrapIfTooLong
```

### -IndexerClosingBracketOnNewLine

Place the closing delimiter of indexers on a new line.

```yaml
Type: NewLinePlacement
Required: False
Position: Named
Accept pipeline input: False
Accepted values: DoNotCare, NewLine, SameLine
```

### -IndexerDeclarationClosingBracketOnNewLine

Place the closing delimiter of indexer declarations on a new line.

```yaml
Type: NewLinePlacement
Required: False
Position: Named
Accept pipeline input: False
Accepted values: DoNotCare, NewLine, SameLine
```

### -IndexerDeclarationParameterWrapping

Choose when indexer parameters wrap onto multiple lines.

```yaml
Type: Wrapping
Required: False
Position: Named
Accept pipeline input: False
Accepted values: DoNotWrap, WrapAlways, WrapIfTooLong
```

### -InterfaceBraceStyle

Choose opening-brace placement for interfaces.

```yaml
Type: BraceStyle
Required: False
Position: Named
Accept pipeline input: False
Accepted values: EndOfLine, EndOfLineWithoutSpace, NextLine, NextLineShifted, NextLineShifted2, BannerStyle
```

### -IsBuiltIn

Mark the formatting profile as built-in. Does not select a source layout.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -KeepCommentsAtFirstColumn

Keep comments that start in the first column at that column.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -MethodBraceStyle

Choose opening-brace placement for methods.

```yaml
Type: BraceStyle
Required: False
Position: Named
Accept pipeline input: False
Accepted values: EndOfLine, EndOfLineWithoutSpace, NextLine, NextLineShifted, NextLineShifted2, BannerStyle
```

### -MethodCallArgumentWrapping

Choose when method-call arguments wrap onto multiple lines.

```yaml
Type: Wrapping
Required: False
Position: Named
Accept pipeline input: False
Accepted values: DoNotWrap, WrapAlways, WrapIfTooLong
```

### -MethodCallClosingParenthesesOnNewLine

Place the closing delimiter of method calls on a new line.

```yaml
Type: NewLinePlacement
Required: False
Position: Named
Accept pipeline input: False
Accepted values: DoNotCare, NewLine, SameLine
```

### -MethodDeclarationClosingParenthesesOnNewLine

Place the closing delimiter of method declarations on a new line.

```yaml
Type: NewLinePlacement
Required: False
Position: Named
Accept pipeline input: False
Accepted values: DoNotCare, NewLine, SameLine
```

### -MethodDeclarationParameterWrapping

Choose when method parameters wrap onto multiple lines.

```yaml
Type: Wrapping
Required: False
Position: Named
Accept pipeline input: False
Accepted values: DoNotWrap, WrapAlways, WrapIfTooLong
```

### -MinimumBlankLinesAfterUsings

The minimum number of blank lines after using directives.

```yaml
Type: Int32
Required: False
Position: Named
Accept pipeline input: False
```

### -MinimumBlankLinesAroundRegion

The minimum number of blank lines around region.

```yaml
Type: Int32
Required: False
Position: Named
Accept pipeline input: False
```

### -MinimumBlankLinesBeforeFirstDeclaration

The minimum number of blank lines before first declaration.

```yaml
Type: Int32
Required: False
Position: Named
Accept pipeline input: False
```

### -MinimumBlankLinesBeforeUsings

The minimum number of blank lines before using directives.

```yaml
Type: Int32
Required: False
Position: Named
Accept pipeline input: False
```

### -MinimumBlankLinesBetweenEventFields

The minimum number of blank lines between event fields.

```yaml
Type: Int32
Required: False
Position: Named
Accept pipeline input: False
```

### -MinimumBlankLinesBetweenFields

The minimum number of blank lines between fields.

```yaml
Type: Int32
Required: False
Position: Named
Accept pipeline input: False
```

### -MinimumBlankLinesBetweenMembers

The minimum number of blank lines between members.

```yaml
Type: Int32
Required: False
Position: Named
Accept pipeline input: False
```

### -MinimumBlankLinesBetweenTypes

The minimum number of blank lines between types.

```yaml
Type: Int32
Required: False
Position: Named
Accept pipeline input: False
```

### -MinimumBlankLinesInsideRegion

The minimum number of blank lines inside region.

```yaml
Type: Int32
Required: False
Position: Named
Accept pipeline input: False
```

### -Name

A label for the formatting profile. Does not change the source layout.

```yaml
Type: String
Required: False
Position: Named
Accept pipeline input: False
```

### -NamespaceBraceStyle

Choose opening-brace placement for namespaces.

```yaml
Type: BraceStyle
Required: False
Position: Named
Accept pipeline input: False
Accepted values: EndOfLine, EndOfLineWithoutSpace, NextLine, NextLineShifted, NextLineShifted2, BannerStyle
```

### -NewLineAferIndexerDeclarationOpenBracket

Choose line breaks after indexer declaration open bracket.

```yaml
Type: NewLinePlacement
Required: False
Position: Named
Accept pipeline input: False
Accepted values: DoNotCare, NewLine, SameLine
```

### -NewLineAferIndexerOpenBracket

Choose line breaks after indexer open bracket.

```yaml
Type: NewLinePlacement
Required: False
Position: Named
Accept pipeline input: False
Accepted values: DoNotCare, NewLine, SameLine
```

### -NewLineAferMethodCallOpenParentheses

Choose line breaks after method call open parentheses.

```yaml
Type: NewLinePlacement
Required: False
Position: Named
Accept pipeline input: False
Accepted values: DoNotCare, NewLine, SameLine
```

### -NewLineAferMethodDeclarationOpenParentheses

Choose line breaks after method declaration open parentheses.

```yaml
Type: NewLinePlacement
Required: False
Position: Named
Accept pipeline input: False
Accepted values: DoNotCare, NewLine, SameLine
```

### -NewLineAfterConstructorInitializerColon

Choose line breaks after constructor initializer colon.

```yaml
Type: NewLinePlacement
Required: False
Position: Named
Accept pipeline input: False
Accepted values: DoNotCare, NewLine, SameLine
```

### -NewLineBeforeConstructorInitializerColon

Choose line breaks before constructor initializer colon.

```yaml
Type: NewLinePlacement
Required: False
Position: Named
Accept pipeline input: False
Accepted values: DoNotCare, NewLine, SameLine
```

### -NewLineBeforeNewQueryClause

Choose line breaks before new query clause.

```yaml
Type: NewLinePlacement
Required: False
Position: Named
Accept pipeline input: False
Accepted values: DoNotCare, NewLine, SameLine
```

### -PropertyBraceStyle

Choose opening-brace placement for properties.

```yaml
Type: BraceStyle
Required: False
Position: Named
Accept pipeline input: False
Accepted values: EndOfLine, EndOfLineWithoutSpace, NextLine, NextLineShifted, NextLineShifted2, BannerStyle
```

### -PropertyGetBraceStyle

Choose opening-brace placement for property getters.

```yaml
Type: BraceStyle
Required: False
Position: Named
Accept pipeline input: False
Accepted values: EndOfLine, EndOfLineWithoutSpace, NextLine, NextLineShifted, NextLineShifted2, BannerStyle
```

### -PropertySetBraceStyle

Choose opening-brace placement for property setters.

```yaml
Type: BraceStyle
Required: False
Position: Named
Accept pipeline input: False
Accepted values: EndOfLine, EndOfLineWithoutSpace, NextLine, NextLineShifted, NextLineShifted2, BannerStyle
```

### -RemoveEndOfLineWhiteSpace

Remove trailing whitespace from lines.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SimpleGetBlockFormatting

Choose single-line or multiline formatting for simple getters.

```yaml
Type: PropertyFormatting
Required: False
Position: Named
Accept pipeline input: False
Accepted values: SingleLine, MultipleLines
```

### -SimplePropertyFormatting

Choose single-line or multiline formatting for simple properties.

```yaml
Type: PropertyFormatting
Required: False
Position: Named
Accept pipeline input: False
Accepted values: SingleLine, MultipleLines
```

### -SimpleSetBlockFormatting

Choose single-line or multiline formatting for simple setters.

```yaml
Type: PropertyFormatting
Required: False
Position: Named
Accept pipeline input: False
Accepted values: SingleLine, MultipleLines
```

### -SpaceAfterBracketComma

Add a space after commas inside brackets.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceAfterConditionalOperatorCondition

Add a space after the ? in conditional expressions.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceAfterConditionalOperatorSeparator

Add a space after the : in conditional expressions.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceAfterConstructorDeclarationParameterComma

Add a space after commas in constructor parameter lists.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceAfterDelegateDeclarationParameterComma

Add a space after commas in delegate parameter lists.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceAfterFieldDeclarationComma

Add a space after commas in field declarations.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceAfterForSemicolon

Add a space after semicolons in for statements.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceAfterIndexerDeclarationParameterComma

Add a space after commas in indexer parameter lists.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceAfterLocalVariableDeclarationComma

Add a space after commas in local variable declarations.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceAfterMethodCallParameterComma

Add a space after commas in method calls.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceAfterMethodDeclarationParameterComma

Add a space after commas in method parameter lists.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceAfterNewParameterComma

Add a space after commas in constructor calls.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceAfterTypecast

Add a space after casts.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceAfterUnsafeAddressOfOperator

Add a space after the unsafe address-of operator &.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceAfterUnsafeAsteriskOfOperator

Add a space after the unsafe pointer operator *.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceAroundAdditiveOperator

Add a space around additive operators such as + and -.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceAroundAssignment

Add a space around assignment operators.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceAroundBitwiseOperator

Add a space around bitwise operators.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceAroundEqualityOperator

Add a space around equality operators.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceAroundLogicalOperator

Add a space around logical operators.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceAroundMultiplicativeOperator

Add a space around multiplication, division, and remainder operators.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceAroundNullCoalescingOperator

Add a space around the null-coalescing operator ??.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceAroundRelationalOperator

Add a space around relational operators.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceAroundShiftOperator

Add a space around shift operators.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceAroundUnsafeArrowOperator

Add a space around the unsafe member-access operator ->.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceBeforeAnonymousMethodParentheses

Add a space before the parentheses of anonymous methods.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceBeforeArrayDeclarationBrackets

Add a space before array-declaration brackets.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceBeforeBracketComma

Add a space before commas inside brackets.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceBeforeCatchParentheses

Add a space before the parentheses of catch clauses.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceBeforeConditionalOperatorCondition

Add a space before the ? in conditional expressions.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceBeforeConditionalOperatorSeparator

Add a space before the : in conditional expressions.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceBeforeConstructorDeclarationParameterComma

Add a space before commas in constructor parameter lists.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceBeforeConstructorDeclarationParentheses

Add a space before the parentheses of constructor declarations.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceBeforeDelegateDeclarationParameterComma

Add a space before commas in delegate parameter lists.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceBeforeDelegateDeclarationParentheses

Add a space before the parentheses of delegate declarations.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceBeforeFieldDeclarationComma

Add a space before commas in field declarations.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceBeforeForeachParentheses

Add a space before the parentheses of foreach statements.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceBeforeForParentheses

Add a space before the parentheses of for statements.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceBeforeForSemicolon

Add a space before semicolons in for statements.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceBeforeIfParentheses

Add a space before the parentheses of if statements.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceBeforeIndexerDeclarationBracket

Add a space before indexer-declaration brackets.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceBeforeIndexerDeclarationParameterComma

Add a space before commas in indexer parameter lists.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceBeforeLocalVariableDeclarationComma

Add a space before commas in local variable declarations.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceBeforeLockParentheses

Add a space before the parentheses of lock statements.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceBeforeMethodCallParameterComma

Add a space before commas in method calls.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceBeforeMethodCallParentheses

Add a space before the parentheses of method calls.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceBeforeMethodDeclarationParameterComma

Add a space before commas in method parameter lists.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceBeforeMethodDeclarationParentheses

Add a space before the parentheses of method declarations.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceBeforeNewParameterComma

Add a space before commas in constructor calls.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceBeforeNewParentheses

Add a space before the parentheses of constructor calls.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceBeforeSemicolon

Add a space before statement semicolons.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceBeforeSizeOfParentheses

Add a space before the parentheses of sizeof expressions.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceBeforeSwitchParentheses

Add a space before the parentheses of switch statements.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceBeforeTypeOfParentheses

Add a space before the parentheses of typeof expressions.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceBeforeUsingParentheses

Add a space before the parentheses of using statements.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceBeforeWhileParentheses

Add a space before the parentheses of while statements.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceBetweenEmptyConstructorDeclarationParentheses

Add a space inside empty parentheses in constructor declarations.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceBetweenEmptyDelegateDeclarationParentheses

Add a space inside empty parentheses in delegate declarations.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceBetweenEmptyMethodCallParentheses

Add a space inside empty parentheses in method calls.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceBetweenEmptyMethodDeclarationParentheses

Add a space inside empty parentheses in method declarations.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceBetweenParameterAttributeSections

Add a space between attribute sections on parameters.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceInNamedArgumentAfterDoubleColon

Add a space after the named-argument separator.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpacesBeforeBrackets

Add a space before brackets.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpacesBetweenEmptyNewParentheses

Add a space inside empty parentheses in constructor calls.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpacesWithinBrackets

Add spaces inside brackets.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpacesWithinCastParentheses

Add spaces inside the parentheses of cast expressions.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpacesWithinCatchParentheses

Add spaces inside the parentheses of catch clauses.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpacesWithinCheckedExpressionParantheses

Add spaces inside the parentheses of checked expressions.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpacesWithinForeachParentheses

Add spaces inside the parentheses of foreach statements.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpacesWithinForParentheses

Add spaces inside the parentheses of for statements.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpacesWithinIfParentheses

Add spaces inside the parentheses of if statements.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpacesWithinLockParentheses

Add spaces inside the parentheses of lock statements.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpacesWithinNewParentheses

Add spaces inside the parentheses of constructor calls.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpacesWithinParentheses

Add spaces inside parentheses.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpacesWithinSizeOfParentheses

Add spaces inside the parentheses of sizeof expressions.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpacesWithinSwitchParentheses

Add spaces inside the parentheses of switch statements.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpacesWithinTypeOfParentheses

Add spaces inside the parentheses of typeof expressions.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpacesWithinUsingParentheses

Add spaces inside the parentheses of using statements.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpacesWithinWhileParentheses

Add spaces inside the parentheses of while statements.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceWithinAnonymousMethodParentheses

Add spaces inside the parentheses of anonymous methods.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceWithinConstructorDeclarationParentheses

Add spaces inside the parentheses of constructor declarations.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceWithinDelegateDeclarationParentheses

Add spaces inside the parentheses of delegate declarations.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceWithinIndexerDeclarationBracket

Add spaces inside indexer-declaration brackets.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceWithinMethodCallParentheses

Add spaces inside the parentheses of method calls.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -SpaceWithinMethodDeclarationParentheses

Add spaces inside the parentheses of method declarations.

```yaml
Type: SwitchParameter
Required: False
Position: Named
Accept pipeline input: False
```

### -StatementBraceStyle

Choose opening-brace placement for statements.

```yaml
Type: BraceStyle
Required: False
Position: Named
Accept pipeline input: False
Accepted values: EndOfLine, EndOfLineWithoutSpace, NextLine, NextLineShifted, NextLineShifted2, BannerStyle
```

### -StructBraceStyle

Choose opening-brace placement for structs.

```yaml
Type: BraceStyle
Required: False
Position: Named
Accept pipeline input: False
Accepted values: EndOfLine, EndOfLineWithoutSpace, NextLine, NextLineShifted, NextLineShifted2, BannerStyle
```

### -UsingPlacement

Place using directives at the top of the file or inside the namespace.

```yaml
Type: UsingPlacement
Required: False
Position: Named
Accept pipeline input: False
Accepted values: TopOfFile, InsideNamespace
```

### -WhileNewLinePlacement

Choose whether while starts on a new line.

```yaml
Type: NewLinePlacement
Required: False
Position: Named
Accept pipeline input: False
Accepted values: DoNotCare, NewLine, SameLine
```

## INPUTS

None.

## OUTPUTS

ICSharpCode.Decompiler.CSharp.OutputVisitor.CSharpFormattingOptions. Pass the object to New-DecompilerSetting -CSharpFormattingOptions.

## RELATED LINKS

[New-DecompilerSetting](New-DecompilerSetting.md)
[Expand-Type](Expand-Type.md)
