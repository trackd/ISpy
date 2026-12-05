BeforeAll {
    Import-Module ([IO.Path]::Combine($PSScriptRoot, '..', 'output', 'ISpy.psd1')) -ErrorAction Stop
    $script:compatReferences = [Microsoft.CodeAnalysis.MetadataReference[]]@(
        Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll' | ForEach-Object {
            [Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile($_.FullName)
        }
    )
    function New-CompatibilityPair {
        [Diagnostics.CodeAnalysis.SuppressMessageAttribute('PSUseShouldProcessForStateChangingFunctions', '',
            Justification = 'Test-only compiler helper writes isolated TestDrive fixtures.')]
        [CmdletBinding()]
        param([string]$Before, [string]$After, [string]$AssemblyName = 'UpgradeFixture', [string[]]$AdditionalReferences = @(),
            [string[]]$BeforeReferences = @(), [string[]]$AfterReferences = @())
        $sourceIndex = 0
        $paths = foreach ($source in @($Before, $After)) {
            $directory = Join-Path $TestDrive ([Guid]::NewGuid().ToString('N'))
            [void][IO.Directory]::CreateDirectory($directory)
            $path = Join-Path $directory ($AssemblyName + '.dll')
            $tree = [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($source)
            $options = [Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new([Microsoft.CodeAnalysis.OutputKind]::DynamicallyLinkedLibrary)
            [Microsoft.CodeAnalysis.MetadataReference[]]$references = @($script:compatReferences)
            $sideReferences = if ($sourceIndex++ -eq 0) { $BeforeReferences } else { $AfterReferences }
            foreach ($reference in @($AdditionalReferences) + @($sideReferences)) {
                $references += [Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile($reference)
            }
            $compiler = [Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create($AssemblyName,
                [Microsoft.CodeAnalysis.SyntaxTree[]]@($tree), $references, $options)
            $stream = [IO.File]::Create($path)
            try {
                $emitted = $compiler.Emit($stream)
                if (-not $emitted.Success) { throw ($emitted.Diagnostics -join [Environment]::NewLine) }
            }
            finally { $stream.Dispose() }
            $path
        }
        [pscustomobject]@{ Before = $paths[0]; After = $paths[1] }
    }
}

Describe 'Assembly upgrade compatibility assessment' {
    It 'Classifies added abstract accessors as breaking but permits concrete accessors' {
        foreach ($declaration in @('public interface Api', 'public abstract class Api')) {
            $abstract = if ($declaration -like '*abstract*') { 'abstract ' } else { '' }
            $pair = New-CompatibilityPair "$declaration { public ${abstract}int Value { get; } }" `
                "$declaration { public ${abstract}int Value { get; set; } }"
            $report = Test-AssemblyCompatibility $pair.Before $pair.After -IncludeMetadata -ErrorAction Stop
            $finding = @($report.Findings | Where-Object RuleId -EQ AbstractAccessorAdded)
            $finding.Count | Should -Be 1
            $finding[0].Severity | Should -Be Breaking
            $finding[0].Impact.ToString() | Should -Be 'Binary, Source'
        }
        $pair = New-CompatibilityPair 'public class Api { public int Value { get; } }' `
            'public class Api { public int Value { get; set; } }'
        (Test-AssemblyCompatibility $pair.Before $pair.After -ErrorAction Stop).HasBreakingChanges | Should -BeFalse
    }

    It 'Reviews dynamic annotations without reporting changed CLR signatures' {
        $source = 'public class Api { public object Echo(object value) => value; public System.Collections.Generic.List<object> Items(System.Collections.Generic.List<object> values) => values; public (object[], object) Pair() => default; }'
        $pair = New-CompatibilityPair $source ($source.Replace('object', 'dynamic'))
        $report = Test-AssemblyCompatibility $pair.Before $pair.After -ErrorAction Stop
        $report.HasBreakingChanges | Should -BeFalse
        $report.RequiresReview | Should -BeTrue
        @($report.Findings | Where-Object RuleId -In ReturnOrValueTypeChanged,ParameterTypeChanged,SignatureChanged).Count | Should -Be 0
        @($report.Findings | Where-Object RuleId -EQ ParameterAnnotationChanged).Count | Should -Be 2
    }

    It 'Fails rather than reporting clean compatibility when a public contract dependency is missing' {
        $dependency = New-CompatibilityPair 'public class MissingModel {}' 'public class MissingModel {}' -AssemblyName MissingContract
        $pair = New-CompatibilityPair 'public class Api { public MissingModel Read() => null; }' `
            'public class Api { public MissingModel Read() => null; }' -AdditionalReferences $dependency.Before
        foreach ($command in @('Compare-Assembly', 'Test-AssemblyCompatibility')) {
            $readErrors = @()
            @(& $command $pair.Before $pair.After -ErrorAction SilentlyContinue -ErrorVariable readErrors).Count | Should -Be 0
            $readErrors.Count | Should -Be 1
            $readErrors[0].Exception.ToString() | Should -Match MissingContract
        }
    }

    It 'Labels reordered attribute null transitions using the matching snapshot side' {
        $definitions = 'using System; public class FirstAttribute : Attribute {} public class MarkAttribute : Attribute { public string Label { get; set; } } '
        foreach ($values in @(@('null', '"after"'), @('"before"', 'null'))) {
            $pair = New-CompatibilityPair ($definitions + "[First, Mark(Label=$($values[0]))] public class Api {}") `
                ($definitions + "[Mark(Label=$($values[1])), First] public class Api {}")
            $finding = (Test-AssemblyCompatibility $pair.Before $pair.After -ErrorAction Stop).Findings | Where-Object Identity -EQ 'T:Api'
            $finding.Changes.Count | Should -Be 1
            $finding.Changes[0].Subject | Should -Be 'MarkAttribute.Label'
        }
    }

    It 'Keeps generated member metadata inventory when source is requested with IncludeAll <includeAll>' -ForEach @(
        @{ includeAll = $false }
        @{ includeAll = $true }
    ) {
        $pair = New-CompatibilityPair 'public delegate int Handler(int value); public record Model(int Value); public class Api { public System.Func<int> Build() => () => 1; }' `
            'public delegate long Handler(int value); public record Model(long Value); public class Api { public System.Func<System.Func<int>> Build() => () => () => 2; }'
        $metadata = @(Compare-Assembly $pair.Before $pair.After -IncludeAll:$includeAll -ErrorAction Stop)
        $source = @(Compare-Assembly $pair.Before $pair.After -IncludeAll:$includeAll -IncludeSource -ErrorAction Stop)
        foreach ($identity in $metadata.Identity) { $source.Identity | Should -Contain $identity }
        ($source | Where-Object Identity -EQ 'M:Handler.Invoke(System.Int32)').After.Type.FullName | Should -Be 'System.Int64'
    }

    It 'Excludes generated regex implementation name churn from the public default using source mode <includeSource>' -ForEach @(
        @{ includeSource = $false }
        @{ includeSource = $true }
    ) {
        $source = @'
public record Model(int Value);
public delegate int Handler(int value);
public class Api { public Model Current { get; set; } }
namespace System.Text.RegularExpressions.Generated {
    [System.Runtime.CompilerServices.CompilerGenerated]
    internal static class RegexGenerator_FAAAA {
        public sealed class Factory { public const string Pattern = "a+"; }
    }
}
'@
        $pair = New-CompatibilityPair $source ($source.Replace('RegexGenerator_FAAAA', 'RegexGenerator_FBBBB'))
        @(Compare-Assembly -IncludeMetadata $pair.Before $pair.After -IncludeSource:$includeSource -ErrorAction Stop).Count | Should -Be 0
        $all = @(Compare-Assembly -IncludeMetadata $pair.Before $pair.After -IncludeAll -IncludeSource:$includeSource -ErrorAction Stop)
        $generated = @($all | Where-Object Identity -Like '*RegularExpressions.Generated*')
        $generated.Count | Should -BeGreaterThan 0
        $generated.ChangeKind | Should -Contain 'Added'
        $generated.ChangeKind | Should -Contain 'Removed'
        (Test-AssemblyCompatibility $pair.Before $pair.After -ErrorAction Stop).Findings.Count | Should -Be 0
        $changed = New-CompatibilityPair $source ($source.Replace('Model(int Value)', 'Model(long Value)'))
        $model = Compare-Assembly -IncludeMetadata $changed.Before $changed.After -IncludeSource:$includeSource -ErrorAction Stop | Where-Object Identity -EQ 'T:Model'
        $model.After.Members.Keys | Should -Contain 'M:Model.op_Equality(Model,Model)'
        $model.After.Members['P:Model.Value'].Type.FullName | Should -Be 'System.Int64'
    }

    It 'Detects defining assembly changes in return and parameter types including generic arguments' {
        $a = New-CompatibilityPair 'namespace N { public class Model {} }' 'namespace N { public class Model {} }' -AssemblyName ScopeA
        $b = New-CompatibilityPair 'namespace N { public class Model {} }' 'namespace N { public class Model {} }' -AssemblyName ScopeB
        $api = 'public class Api { public N.Model Get() => null; public void Read(N.Model value) {} public System.Collections.Generic.List<N.Model> GetMany() => null; public void ReadMany(System.Collections.Generic.List<N.Model> values) {} public (N.Model, int) GetPair() => default; public void ReadPair((N.Model, int) value) {} }'
        $pair = New-CompatibilityPair $api $api -BeforeReferences $a.Before -AfterReferences $b.After
        foreach ($path in @($pair.Before, $pair.After)) {
            Copy-Item -LiteralPath $a.Before, $b.After -Destination (Split-Path $path)
        }
        $report = Test-AssemblyCompatibility $pair.Before $pair.After -IncludeMetadata -ErrorAction Stop
        $report.HasBreakingChanges | Should -BeTrue
        foreach ($method in @('Get', 'GetMany', 'GetPair')) {
            $finding = @($report.Findings | Where-Object { $_.RuleId -eq 'ReturnOrValueTypeChanged' -and $_.Metadata.Before.Name -eq $method })
            $finding.Count | Should -Be 1
            $finding[0].Severity | Should -Be Breaking
        }
        @($report.Findings | Where-Object RuleId -EQ ParameterTypeChanged).Count | Should -Be 3
        $get = Compare-Assembly -IncludeMetadata $pair.Before $pair.After -ErrorAction Stop | Where-Object Identity -EQ 'M:Api.Get'
        $get.Before.Type.Assembly.Name | Should -Be ScopeA
        $get.After.Type.Assembly.Name | Should -Be ScopeB
        ($get.Differences | Where-Object Path -EQ '/Type/Assembly/Name').Before | Should -Be ScopeA
        ($get.Differences | Where-Object Path -EQ '/Type/Assembly/Name').After | Should -Be ScopeB
        $json = $get | ConvertTo-Json -Depth 40 | ConvertFrom-Json
        $json.After.Type.Assembly.Name | Should -Be ScopeB
    }

    It 'Keeps source impact when a removed overload leaves an incompatible alternative' {
        $pair = New-CompatibilityPair 'public class Api { public void Read(int value) {} public void Read(string value) {} }' `
            'public class Api { public void Read(string value) {} }'
        $finding = (Test-AssemblyCompatibility $pair.Before $pair.After -ErrorAction Stop).Findings | Where-Object RuleId -EQ DeclarationRemoved
        $finding.Identity | Should -Be 'M:Api.Read(System.Int32)'
        $finding.Impact.ToString() | Should -Be 'Binary, Source'
    }

    It 'Treats appended optional parameters as source breaks for method group consumers' {
        $pair = New-CompatibilityPair 'public class Api { public void Read(int value) {} }' `
            'public class Api { public void Read(int value, int count = 0) {} }'
        $finding = (Test-AssemblyCompatibility $pair.Before $pair.After -ErrorAction Stop).Findings | Where-Object RuleId -EQ SignatureChanged
        $finding.Impact.ToString() | Should -Be 'Binary, Source'
        $consumer = 'public class Consumer { public System.Action<int> Bind(Api api) => api.Read; }'
        { New-CompatibilityPair $consumer $consumer -AssemblyName ConsumerFixture -AdditionalReferences $pair.Before } | Should -Not -Throw
        { New-CompatibilityPair $consumer $consumer -AssemblyName ConsumerFixture -AdditionalReferences $pair.After } | Should -Throw -ExpectedMessage '*CS0123*'
    }

    It 'Reuses detached type references without merging nullable annotations or dropping raw member changes' {
        $before = '#nullable enable
public class Api { public int Read(int value = 1) => value; public void Write(int value = 1) {} public string? Maybe() => null; public string Required() => ""; }'
        $pair = New-CompatibilityPair $before ($before.Replace('value = 1', 'value = 2'))
        $raw = @(Compare-Assembly -IncludeMetadata $pair.Before $pair.After -ErrorAction Stop)
        $type = ($raw | Where-Object Identity -EQ 'T:Api').After
        $read = $type.Members['M:Api.Read(System.Int32)']
        $write = $type.Members['M:Api.Write(System.Int32)']
        [object]::ReferenceEquals($read.Parameters[0].Type, $write.Parameters[0].Type) | Should -BeTrue
        $type.Members['M:Api.Maybe'].Type.Nullability | Should -Not -Be $type.Members['M:Api.Required'].Type.Nullability
        { ([Collections.IList]$read.Parameters[0].Type.GenericArguments).Add($read.Type) } | Should -Throw
        @((($raw | Where-Object Identity -EQ 'T:Api').Differences) | Where-Object Path -Like '/Members/*').Count | Should -BeGreaterThan 0
        $report = Test-AssemblyCompatibility $pair.Before $pair.After -ErrorAction Stop
        $report.Findings.Count | Should -Be 2
        @($report.Findings | Where-Object Identity -EQ 'T:Api').Count | Should -Be 0
    }

    It 'Keeps assembly version updates separate from defining type scope' {
        $pair = New-CompatibilityPair '[assembly: System.Reflection.AssemblyVersion("1.0.0.0")] public class Api { public Api Read() => this; }' `
            '[assembly: System.Reflection.AssemblyVersion("2.0.0.0")] public class Api { public Api Read() => this; }'
        $report = Test-AssemblyCompatibility $pair.Before $pair.After -IncludeInformation -ErrorAction Stop
        $report.Findings.Count | Should -Be 1
        $report.Findings[0].RuleId | Should -Be AssemblyVersionChanged
        $report.HasBreakingChanges | Should -BeFalse
    }

    It '<Command> rejects different assembly names and permits an explicit override' -ForEach @(
        @{ Command = 'Compare-Assembly'; Suffix = 'ISpy.Cmdlets.CompareAssemblyCmdlet' }
        @{ Command = 'Test-AssemblyCompatibility'; Suffix = 'ISpy.Cmdlets.TestAssemblyCompatibilityCmdlet' }
    ) {
        $pair = New-CompatibilityPair 'public class Api {}' 'public class Api {}'
        $other = New-CompatibilityPair 'public class Api {}' 'public class Api {}' -AssemblyName OtherLibrary
        # Filenames must not determine assembly identity.
        $renamed = Join-Path (Split-Path $other.After) 'UpgradeFixture.dll'
        Copy-Item -LiteralPath $other.After -Destination $renamed
        $comparisonErrors = @()
        @(& $Command $pair.Before $renamed -AllowNameMismatch:$false -ErrorAction SilentlyContinue -ErrorVariable comparisonErrors).Count | Should -Be 0
        $comparisonErrors.Count | Should -Be 1
        $comparisonErrors[0].FullyQualifiedErrorId | Should -Be "AssemblyNameMismatch,$Suffix"
        $comparisonErrors[0].CategoryInfo.Category | Should -Be InvalidArgument
        $comparisonErrors[0].Exception.Message | Should -Match 'UpgradeFixture.*OtherLibrary.*AllowNameMismatch'
        { & $Command $pair.Before $renamed -ErrorAction Stop } | Should -Throw -ErrorId "AssemblyNameMismatch,$Suffix"
        $allowed = @(& $Command $pair.Before $renamed -AllowNameMismatch -ErrorAction Stop)
        if ($Command -eq 'Compare-Assembly') {
            ($allowed | Where-Object Identity -EQ 'A:Identity').After.Name | Should -Be OtherLibrary
        }
        else {
            $allowed.Count | Should -Be 1
            ($allowed[0].Findings | Where-Object RuleId -EQ AssemblyIdentityChanged).Severity | Should -Be Breaking
        }
        $comparisonErrors = @()
        $records = @($renamed, $pair.After | & $Command -ReferencePath $pair.Before -ErrorAction SilentlyContinue -ErrorVariable comparisonErrors)
        $comparisonErrors.Count | Should -Be 1
        if ($Command -eq 'Compare-Assembly') { $records.Count | Should -Be 0 }
        else {
            $records.Count | Should -Be 1
            $records[0].DifferencePath | Should -Be $pair.After
        }
    }

    It 'Pairs inserted parameters with typed deltas and leaves ambiguous overloads unpaired' {
        $pair = New-CompatibilityPair 'public class Api { public void Read(int id, string mode) {} }' `
            'public class Api { public void Read(long id, bool enabled, string mode) {} }'
        $report = Test-AssemblyCompatibility $pair.Before $pair.After -IncludeMetadata -ErrorAction Stop
        $signature = @($report.Findings | Where-Object RuleId -EQ SignatureChanged)
        $signature.Count | Should -Be 1
        ($signature[0].Changes | Where-Object Subject -EQ 'Parameter id.Type').After | Should -Be 'System.Int64'
        ($signature[0].Changes | Where-Object Subject -EQ 'Parameter enabled.IsOptional').After | Should -BeFalse
        ($signature[0].Changes | Where-Object Subject -EQ 'Parameter mode.Position').After | Should -Be 2
        $signature[0].Metadata.Before.Identity | Should -Be 'M:Api.Read(System.Int32,System.String)'
        $signature[0].Metadata.After.Identity | Should -Be 'M:Api.Read(System.Int64,System.Boolean,System.String)'
        $ambiguous = New-CompatibilityPair 'public class Api { public void Read(int id) {} public void Read(string id) {} }' `
            'public class Api { public void Read(long id) {} public void Read(double id) {} }'
        $report = Test-AssemblyCompatibility $ambiguous.Before $ambiguous.After -IncludeMetadata -ErrorAction Stop
        @($report.Findings | Where-Object RuleId -EQ SignatureChanged).Count | Should -Be 0
        $removed = @($report.Findings | Where-Object RuleId -EQ DeclarationRemoved)
        $removed.Count | Should -Be 2
        $removed[0].Metadata.Candidates.Count | Should -Be 2
    }

    It 'Ignores attribute and named argument reordering in both comparison commands' {
        $definitions = @'
using System;
public class FirstAttribute : Attribute {}
public class MarkAttribute : Attribute {
    public MarkAttribute(int id) {} public string Label { get; set; } public int Order { get; set; }
}
'@
        $pair = New-CompatibilityPair ($definitions + '[First, Mark(1, Label="same", Order=2)] public class Api {}') `
            ($definitions + '[Mark(1, Order=2, Label="same"), First] public class Api {}')
        @(Compare-Assembly -IncludeMetadata $pair.Before $pair.After -ErrorAction Stop).Count | Should -Be 0
        (Test-AssemblyCompatibility $pair.Before $pair.After -ErrorAction Stop).Findings.Count | Should -Be 0
    }

    It 'Reports attribute insertions and real named values with correct side-specific paths' {
        $definitions = @'
using System;
public class FirstAttribute : Attribute {} public class LastAttribute : Attribute {}
public class MarkAttribute : Attribute {
    public MarkAttribute(int id) {} public string Label { get; set; } public int Order { get; set; }
}
'@
        $pair = New-CompatibilityPair ($definitions + '[First, Mark(1, Label="before", Order=2)] public class Api {}') `
            ($definitions + '[Mark(1, Order=2, Label="after"), First, Last] public class Api {}')
        $type = Compare-Assembly -IncludeMetadata $pair.Before $pair.After -ErrorAction Stop | Where-Object Identity -EQ 'T:Api'
        $changed = @($type.Differences | Where-Object { $_.Before -ceq 'before' -and $_.After -ceq 'after' })
        $changed.Count | Should -Be 1
        $changed[0] | Should -BeOfType ([ISpy.Models.ISpyDetailedDifference])
        $changed[0].EntityKind | Should -Be AttributeArgument
        $changed[0].FullName | Should -Be Api
        $changed[0].Target | Should -BeOfType ([ISpy.Models.ISpyAttributeArgumentTarget])
        $changed[0].Target.Name | Should -Be Label
        $changed[0].Target.Attribute.Type.FullName | Should -Be MarkAttribute
        foreach ($side in @('Before', 'After')) {
            $value = $type.$side
            foreach ($part in $changed[0].("${side}Path").TrimStart('/').Split('/')) {
                if ($part -match '^\d+$') { $value = $value[[int]$part] } else { $value = $value.$part }
            }
            $value | Should -BeExactly $changed[0].$side
        }
        @($type.Differences | Where-Object ChangeKind -EQ Added).Count | Should -Be 1
        @($type.Differences | Where-Object ChangeKind -EQ Removed).Count | Should -Be 0
        $report = Test-AssemblyCompatibility $pair.Before $pair.After -ErrorAction Stop
        $finding = $report.Findings | Where-Object Identity -EQ 'T:Api'
        $value = $finding.Changes | Where-Object Subject -EQ 'MarkAttribute.Label'
        $value.Before | Should -BeExactly 'before'
        $value.After | Should -BeExactly 'after'
    }

    It 'Preserves repeated attribute multiplicity and does not guess ambiguous replacements' {
        $definitions = 'using System; [AttributeUsage(AttributeTargets.All, AllowMultiple=true)] public class TagAttribute : Attribute { public TagAttribute(int id) {} } '
        $pair = New-CompatibilityPair ($definitions + '[Tag(1), Tag(2), Tag(2)] public class Api {}') `
            ($definitions + '[Tag(2), Tag(1), Tag(2)] public class Api {}')
        @(Compare-Assembly -IncludeMetadata $pair.Before $pair.After -ErrorAction Stop).Count | Should -Be 0
        $pair = New-CompatibilityPair ($definitions + '[Tag(1), Tag(2), Tag(2)] public class Api {}') `
            ($definitions + '[Tag(1), Tag(2)] public class Api {}')
        $type = Compare-Assembly -IncludeMetadata $pair.Before $pair.After -ErrorAction Stop | Where-Object Identity -EQ 'T:Api'
        $type.Differences.Count | Should -Be 1
        $type.Differences[0].ChangeKind | Should -Be Removed
        $pair = New-CompatibilityPair ($definitions + '[Tag(1), Tag(2)] public class Api {}') `
            ($definitions + '[Tag(3), Tag(4)] public class Api {}')
        $type = Compare-Assembly -IncludeMetadata $pair.Before $pair.After -ErrorAction Stop | Where-Object Identity -EQ 'T:Api'
        @($type.Differences | Where-Object ChangeKind -EQ Modified).Count | Should -Be 0
        @($type.Differences | Where-Object ChangeKind -EQ Removed).Count | Should -Be 2
        @($type.Differences | Where-Object ChangeKind -EQ Added).Count | Should -Be 2
    }

    It 'Keeps constructor argument order significant and matches assembly metadata keys' {
        $definitions = 'using System; public class PairAttribute : Attribute { public PairAttribute(int first, int second) {} } '
        $pair = New-CompatibilityPair ($definitions + '[Pair(1, 2)] public class Api {}') `
            ($definitions + '[Pair(2, 1)] public class Api {}')
        $type = Compare-Assembly -IncludeMetadata $pair.Before $pair.After -ErrorAction Stop | Where-Object Identity -EQ 'T:Api'
        @($type.Differences | Where-Object Path -Like '*/ConstructorArguments/*/Value').Count | Should -Be 2
        $pair = New-CompatibilityPair @'
[assembly:System.Reflection.AssemblyMetadata("A","old-a")]
[assembly:System.Reflection.AssemblyMetadata("B","old-b")]
public class Api {}
'@ @'
[assembly:System.Reflection.AssemblyMetadata("B","new-b")]
[assembly:System.Reflection.AssemblyMetadata("A","new-a")]
public class Api {}
'@
        $attributes = Compare-Assembly -IncludeMetadata $pair.Before $pair.After -ErrorAction Stop | Where-Object Identity -EQ 'A:Attributes'
        $attributes.Differences.Count | Should -Be 2
        $attributes.Differences.Before | Should -Contain old-a
        $attributes.Differences.After | Should -Contain new-a
        $attributes.Differences | Where-Object Before -EQ old-a | ForEach-Object After | Should -Be new-a
    }

    It 'Returns focused typed changes by default and exposes full snapshots only when requested' {
        $pair = New-CompatibilityPair 'public class Api { public void Read(int count = 1) {} }' `
            'public class Api { public void Read(int count) {} }'
        $report = Test-AssemblyCompatibility $pair.Before $pair.After -ErrorAction Stop
        $finding = $report.Findings | Where-Object RuleId -EQ ParameterBecameRequired
        @($finding.PSObject.Properties.Name) | Should -Not -Contain Metadata
        @($finding.PSObject.Properties.Name) | Should -Not -Contain Before
        $change = $finding.Changes | Where-Object Subject -EQ 'Parameter count.IsOptional'
        $change.Before | Should -BeOfType ([bool])
        $change.Before | Should -BeTrue
        $change.After | Should -BeFalse
        ($report | Out-String) | Should -Not -Match 'ISpyCompatibilityFinding \{'
        ($finding | Format-List * | Out-String) | Should -Match 'Parameter count.IsOptional: true -> false'
        $json = $report | ConvertTo-Json -Depth 30 | ConvertFrom-Json
        $json.SchemaVersion | Should -Be 2
        @($json.Findings[0].PSObject.Properties.Name) | Should -Not -Contain Metadata
        $detailed = Test-AssemblyCompatibility $pair.Before $pair.After -IncludeMetadata -ErrorAction Stop
        ($detailed.Findings | Where-Object RuleId -EQ ParameterBecameRequired).Metadata.Before.Parameters[0].Type.FullName | Should -Be 'System.Int32'
    }

    It 'Ignores generated version attributes without hiding real attribute contract changes' {
        $pair = New-CompatibilityPair @'
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.0.0.0")]
[assembly: System.Reflection.AssemblyInformationalVersion("1.0.0+before")]
public class Api {}
'@ @'
[assembly: System.Reflection.AssemblyVersion("1.1.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.1.0.0")]
[assembly: System.Reflection.AssemblyInformationalVersion("1.1.0+after")]
public class Api {}
'@
        $report = Test-AssemblyCompatibility $pair.Before $pair.After -ErrorAction Stop
        $report.Findings.Count | Should -Be 0
        $report.RequiresReview | Should -BeFalse
        $info = Test-AssemblyCompatibility $pair.Before $pair.After -IncludeInformation -ErrorAction Stop
        @($info.Findings | Where-Object RuleId -EQ AssemblyVersionChanged).Count | Should -Be 1
        $real = New-CompatibilityPair '[assembly: System.Reflection.AssemblyMetadata("Contract", "old")] public class Api {}' `
            '[assembly: System.Reflection.AssemblyMetadata("Contract", "new")] public class Api {}'
        $finding = (Test-AssemblyCompatibility $real.Before $real.After -ErrorAction Stop).Findings |
            Where-Object RuleId -EQ AttributeContractChanged
        $change = $finding.Changes | Where-Object After -EQ 'new'
        $change.Before | Should -Be 'old'
        $change.Subject | Should -Be 'AssemblyMetadataAttribute[Contract].Value'
        $addedAttribute = New-CompatibilityPair 'public class Api {}' '[System.Obsolete("Use NewApi", true)] public class Api {}'
        $addedFinding = (Test-AssemblyCompatibility $addedAttribute.Before $addedAttribute.After -ErrorAction Stop).Findings |
            Where-Object RuleId -EQ AttributeContractChanged
        $addedFinding.Changes[0].Subject | Should -Be ObsoleteAttribute
        $addedFinding.Changes[0].After | Should -Be '[ObsoleteAttribute]'
    }

    It 'Does not label a replacement signature as a retained-overload addition' {
        $pair = New-CompatibilityPair 'public class Api { public void Read(int count) {} }' `
            'public class Api { public void Read(int count, string mode) {} }'
        $report = Test-AssemblyCompatibility $pair.Before $pair.After -ErrorAction Stop
        $report.Findings.Count | Should -Be 1
        $finding = $report.Findings[0]
        $finding.RuleId | Should -Be SignatureChanged
        ($finding.Changes | Where-Object Subject -EQ Signature).Before | Should -Be 'void Read(int count)'
        ($finding.Changes | Where-Object Subject -EQ Signature).After | Should -Be 'void Read(int count, string mode)'
        $finding.Message | Should -Match "required parameter 'mode' added"
        ($finding.Changes | Where-Object Subject -EQ 'Parameter mode.IsOptional').After | Should -BeOfType ([bool])
        ($finding.Changes | Where-Object Subject -EQ 'Parameter mode.IsOptional').After | Should -BeFalse
        ($finding.Changes | Where-Object Subject -EQ 'Parameter mode.Position').After | Should -Be 1
    }

    It 'Treats removed implementation references as informational rather than contract review' {
        $pair = New-CompatibilityPair 'public class Api { public object Build() => System.Linq.Expressions.Expression.Constant(1); }' `
            'public class Api { public object Build() => new object(); }'
        $report = Test-AssemblyCompatibility $pair.Before $pair.After -ErrorAction Stop
        $report.Findings.Count | Should -Be 0
        $report.RequiresReview | Should -BeFalse
        $information = Test-AssemblyCompatibility $pair.Before $pair.After -IncludeInformation -ErrorAction Stop
        $removed = @($information.Findings | Where-Object RuleId -EQ ReferenceRemoved)
        $removed.Count | Should -BeGreaterThan 0
        $removed[0].Changes[0].Before | Should -BeOfType ([string])
        $removed[0].ToString() | Should -Not -Match 'ISpyReferenceSnapshot \{'
    }

    It 'Returns a clean report for identical contracts and private or body-only changes' {
        $pair = New-CompatibilityPair 'public class Api { public int Read() => 1; private void Secret() {} }' `
            'public class Api { public int Read() => 2; private int Other() => 3; }'
        foreach ($path in @($pair.Before, $pair.After)) {
            $report = Test-AssemblyCompatibility $pair.Before $path -IncludeMetadata -IncludeInformation -ErrorAction Stop
            $report.Status.ToString() | Should -Be 'NoBreakingChangesDetected'
            $report.Findings.Count | Should -Be 0
            $report.HasBreakingChanges | Should -BeFalse
            $report.RequiresReview | Should -BeFalse
        }
    }

    It 'Classifies an optional parameter becoming required as a source break with typed evidence' {
        $pair = New-CompatibilityPair 'public class Api { public void Read(int count = 1) {} }' `
            'public class Api { public void Read(int count) {} }'
        $report = Test-AssemblyCompatibility $pair.Before $pair.After -IncludeMetadata -IncludeInformation -ErrorAction Stop
        $finding = @($report.Findings | Where-Object RuleId -EQ ParameterBecameRequired)
        $finding.Count | Should -Be 1
        $finding[0].Severity.ToString() | Should -Be Breaking
        $finding[0].Impact.ToString() | Should -Be Source
        $finding[0].Metadata.Before.Parameters[0].IsOptional | Should -BeTrue
        $finding[0].Metadata.After.Parameters[0].IsOptional | Should -BeFalse
        $evidence = $finding[0].Metadata.Evidence | Where-Object Path -EQ '/Parameters/0/IsOptional'
        $evidence.Before | Should -BeOfType ([bool])
        $evidence.After | Should -BeFalse
        $report.HasBreakingChanges | Should -BeTrue
    }

    It 'Detects replaced parameter signatures while preserving existing overloads' {
        $pair = New-CompatibilityPair @'
public class Api {
    public void Type(int value) {} public void Required(int value) {}
    public void Optional(int value) {} public void Preserved(int value) {}
}
'@ @'
public class Api {
    public void Type(string value) {} public void Required(int value, int count) {}
    public void Optional(int value, int count = 1) {} public void Preserved(int value) {}
    public void Preserved(int value, int count = 1) {}
}
'@
        $report = Test-AssemblyCompatibility $pair.Before $pair.After -IncludeMetadata -IncludeInformation -ErrorAction Stop
        $removed = @($report.Findings | Where-Object RuleId -EQ SignatureChanged)
        $removed.Count | Should -Be 3
        foreach ($name in @('Type', 'Required', 'Optional')) {
            $finding = $removed | Where-Object { $_.Metadata.Before.Name -eq $name }
            $finding.Severity.ToString() | Should -Be Breaking
            ($finding.Impact -band [ISpy.Models.ISpyCompatibilityImpact]::Binary) | Should -Not -Be 0
            $finding.Metadata.After.Name | Should -Be $name
        }
        @($removed | Where-Object { $_.Metadata.Before.Name -eq 'Preserved' }).Count | Should -Be 0
        ($removed | Where-Object { $_.Metadata.Before.Name -eq 'Optional' }).Impact.ToString() | Should -Be 'Binary, Source'
        ($removed | Where-Object { $_.Metadata.Before.Name -eq 'Type' }).Metadata.After.Parameters[0].Type.FullName | Should -Be 'System.String'
        @($report.Findings | Where-Object { $_.RuleId -eq 'OverloadAdded' -and $_.Metadata.After.Name -eq 'Preserved' }).Count | Should -Be 1
    }

    It 'Detects changed return and model types plus lost setters' {
        $pair = New-CompatibilityPair 'public class Model { public int Id { get; set; } public int Read() => 1; public string Name { get; set; } }' `
            'public class Model { public long Id { get; set; } public string Read() => "one"; public string Name { get; } }'
        $report = Test-AssemblyCompatibility $pair.Before $pair.After -IncludeMetadata -IncludeInformation -ErrorAction Stop
        $typed = @($report.Findings | Where-Object RuleId -EQ ReturnOrValueTypeChanged)
        @($typed | Where-Object Identity -EQ 'M:Model.Read').Count | Should -Be 1
        @($typed | Where-Object Identity -EQ 'P:Model.Id').Count | Should -Be 1
        ($typed | Where-Object Identity -EQ 'M:Model.Read').Metadata.After.Type.FullName | Should -Be 'System.String'
        $focused = ($typed | Where-Object Identity -EQ 'M:Model.Read').Changes
        $focused.Count | Should -Be 1
        $focused[0].Subject | Should -Be 'Return type'
        $focused[0].Before | Should -Be 'System.Int32'
        $focused[0].After | Should -Be 'System.String'
        @($report.Findings | Where-Object { $_.RuleId -eq 'AccessorRemovedOrRestricted' -and $_.Identity -eq 'P:Model.Name' }).Count | Should -Be 1
    }

    It 'Distinguishes named arguments params reference kinds and defaults' {
        $pair = New-CompatibilityPair @'
public class Api {
    public void Rename(int value) {} public void Pack(params int[] values) {}
    public void Reference(ref int count) {} public void Default(int count = 1) {}
}
'@ @'
public class Api {
    public void Rename(int number) {} public void Pack(int[] values) {}
    public void Reference(out int count) { count = 0; } public void Default(int count = 2) {}
}
'@
        $report = Test-AssemblyCompatibility $pair.Before $pair.After -IncludeMetadata -IncludeInformation -ErrorAction Stop
        foreach ($rule in @('ParameterRenamed', 'ParamsRemoved', 'ParameterReferenceKindChanged')) {
            $finding = @($report.Findings | Where-Object RuleId -EQ $rule)
            $finding.Count | Should -Be 1
            $finding[0].Severity.ToString() | Should -Be Breaking
            $finding[0].Impact.ToString() | Should -Be Source
        }
        $default = $report.Findings | Where-Object RuleId -EQ ParameterDefaultChanged
        $default.Severity.ToString() | Should -Be Review
        ($default.Metadata.Evidence | Where-Object Path -EQ '/Parameters/0/DefaultValue').After | Should -Be 2
    }

    It 'Flags new abstract members and model additions without breaking ordinary new types' {
        $pair = New-CompatibilityPair 'public interface IApi {} public class Model {}' `
            'public interface IApi { void Read(); } public class Model { public string Name { get; set; } } public class Extra {}'
        $report = Test-AssemblyCompatibility $pair.Before $pair.After -IncludeMetadata -IncludeInformation -ErrorAction Stop
        ($report.Findings | Where-Object RuleId -EQ AbstractMemberAdded).Identity | Should -Be 'M:IApi.Read'
        ($report.Findings | Where-Object RuleId -EQ ModelShapeChanged).Identity | Should -Be 'P:Model.Name'
        @($report.Findings | Where-Object { $_.Identity -eq 'T:Extra' -and $_.Severity -eq 'Breaking' }).Count | Should -Be 0
    }

    It 'Keeps generic nullability and attribute changes visible as review findings' {
        $pair = New-CompatibilityPair @'
#nullable enable
public class Api { public string Read() => ""; public void Create<T>() {} }
'@ @'
#nullable enable
public class Api { [System.Obsolete] public string? Read() => null; public void Create<T>() where T : class {} }
'@
        $report = Test-AssemblyCompatibility $pair.Before $pair.After -IncludeMetadata -IncludeInformation -ErrorAction Stop
        $report.Status.ToString() | Should -Be ReviewRequired
        $report.HasBreakingChanges | Should -BeFalse
        foreach ($rule in @('GenericContractChanged', 'OutputShapeMetadataChanged', 'AttributeContractChanged')) {
            @($report.Findings | Where-Object RuleId -EQ $rule).Count | Should -BeGreaterThan 0
        }
    }

    It 'Detects static sealed abstract and init-only contract restrictions' {
        $pair = New-CompatibilityPair @'
public class Api {
    public void Read() {} public virtual void Override() {} public int Value { get; set; }
}
public class Extensible {} public class Concrete {}
'@ @'
public class Api {
    public static void Read() {} public void Override() {} public int Value { get; init; }
}
public sealed class Extensible {} public abstract class Concrete {}
'@
        $report = Test-AssemblyCompatibility $pair.Before $pair.After -IncludeMetadata -IncludeInformation -ErrorAction Stop
        foreach ($rule in @('StaticContractChanged', 'VirtualContractRemoved', 'SetterBecameInitOnly', 'DeclarationSealed', 'AbstractContractAdded')) {
            $finding = @($report.Findings | Where-Object RuleId -EQ $rule)
            $finding.Count | Should -Be 1
            $finding[0].Severity.ToString() | Should -Be Breaking
        }
    }

    It 'Requires review when a removed type may have been forwarded' {
        $target = New-CompatibilityPair 'public class Moved {}' 'public class Moved {}' -AssemblyName ForwardTarget
        $pair = New-CompatibilityPair 'public class Moved {}' `
            '[assembly: System.Runtime.CompilerServices.TypeForwardedTo(typeof(Moved))]' -AdditionalReferences $target.After
        Copy-Item -LiteralPath $target.After -Destination (Split-Path $pair.After)
        $report = Test-AssemblyCompatibility $pair.Before $pair.After -IncludeMetadata -IncludeInformation -ErrorAction Stop
        $finding = @($report.Findings | Where-Object Identity -EQ 'T:Moved')
        $finding.Count | Should -Be 1
        $finding[0].Severity.ToString() | Should -Be Review
        $report.HasBreakingChanges | Should -BeFalse
        $report.RequiresReview | Should -BeTrue
    }

    It 'Reports removed types and restricted accessibility but reviews inherited lookup' {
        $pair = New-CompatibilityPair @'
public class Removed {} public class Api { public void Read() {} }
public class Base { public void Inherited() {} } public class Child : Base { public new void Inherited() {} }
'@ @'
public class Api { protected void Read() {} }
public class Base { public void Inherited() {} } public class Child : Base {}
'@
        $report = Test-AssemblyCompatibility $pair.Before $pair.After -IncludeMetadata -IncludeInformation -ErrorAction Stop
        ($report.Findings | Where-Object { $_.RuleId -eq 'DeclarationRemoved' -and $_.Identity -eq 'T:Removed' }).Severity.ToString() | Should -Be Breaking
        ($report.Findings | Where-Object RuleId -EQ AccessibilityReduced).Identity | Should -Be 'M:Api.Read'
        ($report.Findings | Where-Object Identity -EQ 'M:Child.Inherited').Severity.ToString() | Should -Be Review
    }

    It 'Streams independent reports and preserves structured evidence in JSON' {
        $pair = New-CompatibilityPair 'public class Api { public void Read(int count = 1) {} }' `
            'public class Api { public void Read(int count) {} }'
        $candidates = @((Get-Item $pair.Before), [pscustomobject]@{ AssemblyPath = $pair.After })
        $reports = @($candidates |
            Test-AssemblyCompatibility -ReferencePath $pair.Before -IncludeMetadata -IncludeInformation -ErrorAction Stop)
        $reports.Count | Should -Be 2
        $reports[0].HasBreakingChanges | Should -BeFalse
        $reports[1].HasBreakingChanges | Should -BeTrue
        $json = $reports[1] | ConvertTo-Json -Depth 50 -EnumsAsStrings | ConvertFrom-Json
        $json.SchemaVersion | Should -Be 2
        $json.Status | Should -Be BreakingChangesDetected
        $finding = $json.Findings | Where-Object RuleId -EQ ParameterBecameRequired
        $finding.Metadata.Before.Parameters[0].Type.FullName | Should -Be 'System.Int32'
        ($finding.Metadata.Evidence | Where-Object Path -EQ '/Parameters/0/IsOptional').Before | Should -BeTrue
    }

    It 'Does not emit a successful report for missing or corrupt assemblies' {
        $pair = New-CompatibilityPair 'public class Api {}' 'public class Api {}'
        $badPath = Join-Path $TestDrive 'bad.dll'
        Set-Content $badPath 'not an assembly'
        foreach ($path in @($badPath, (Join-Path $TestDrive 'missing.dll'))) {
            $comparisonErrors = @()
            $records = @(Test-AssemblyCompatibility $pair.Before $path -ErrorAction SilentlyContinue -ErrorVariable comparisonErrors)
            $records.Count | Should -Be 0
            $comparisonErrors.Count | Should -Be 1
            $comparisonErrors[0].FullyQualifiedErrorId | Should -Be 'AssemblyCompatibilityFailed,ISpy.Cmdlets.TestAssemblyCompatibilityCmdlet'
            { Test-AssemblyCompatibility $pair.Before $path -IncludeMetadata -IncludeInformation -ErrorAction Stop } |
                Should -Throw -ErrorId 'AssemblyCompatibilityFailed,ISpy.Cmdlets.TestAssemblyCompatibilityCmdlet'
        }
    }
}
