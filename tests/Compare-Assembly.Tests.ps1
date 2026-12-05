BeforeAll {
    Import-Module ([IO.Path]::Combine($PSScriptRoot, '..', 'output', 'ISpy.psd1')) -ErrorAction Stop
    function New-ComparisonFixture {
        [Diagnostics.CodeAnalysis.SuppressMessageAttribute('PSUseShouldProcessForStateChangingFunctions', '',
            Justification = 'Test-only compiler helper writes isolated TestDrive fixtures.')]
        [CmdletBinding()]
        param([string]$Path, [string]$Source)
        [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($Path))
        $tree = [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($Source)
        $references = [Microsoft.CodeAnalysis.MetadataReference[]]@(
            Get-ChildItem (Join-Path $PSHOME 'ref') -Filter '*.dll' | ForEach-Object {
                [Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile($_.FullName)
            }
        )
        $options = [Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new([Microsoft.CodeAnalysis.OutputKind]::DynamicallyLinkedLibrary).WithAllowUnsafe($true)
        $compiler = [Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create('ComparisonFixture',
            [Microsoft.CodeAnalysis.SyntaxTree[]]@($tree), $references, $options)
        $stream = [IO.File]::Create($Path)
        try {
            $emitted = $compiler.Emit($stream)
            if (-not $emitted.Success) { throw ($emitted.Diagnostics -join [Environment]::NewLine) }
        }
        finally { $stream.Dispose() }
    }
    $script:referencePath = Join-Path $TestDrive 'before/ComparisonFixture.dll'
    $script:differencePath = Join-Path $TestDrive 'after/ComparisonFixture.dll'
    New-ComparisonFixture -Path $script:referencePath -Source @'
#nullable enable
using System;
[assembly: System.Reflection.AssemblyMetadata("Fixture", "before")]
namespace ComparisonFixture {
    public class Api {
        public const int Limit = 1;
        protected const int ProtectedLimit = 1;
        private const int PrivateLimit = 1;
        public int Value { get; set; }
        public int Calculate(int value) => value + 1;
        public int LongBody(int value) {
            value = Math.Abs(value + 1);
            value = Math.Abs(value + 2);
            value = Math.Abs(value + 3);
            value = Math.Abs(value + 4);
            value = Math.Abs(value + 5);
            value = Math.Abs(value + 6);
            value = Math.Abs(value + 7);
            value = Math.Abs(value + 8);
            value = Math.Abs(value + 9);
            value = Math.Abs(value + 10);
            value = Math.Abs(value + 11);
            value = Math.Abs(value + 12);
            return value;
        }
        public string Calculate(string value) => value;
        public void Signature(int value) { }
        public event Action Changed { add { } remove { } }
        public T Create<T>(int count = 1) where T : class, new() => new T();
        public System.Threading.Tasks.Task<System.Collections.Generic.List<Model>> Fetch(string? filter = null)
            => System.Threading.Tasks.Task.FromResult(new System.Collections.Generic.List<Model>());
        public (int Id, string Name) Pair() => (1, "one");
        public void Update(ref int count, out string text, params string[] tags) { text = "before"; }
        public void Removed() { }
        private int Secret() => 1;
        public class Nested { public int Read() => 1; }
    }
    public class RemovedType { }
    internal class InternalApi { public const int Limit = 1; }
    public enum Option { First = 1 }
    public delegate int Handler(int value);
    [Shape(typeof(string), 1, 2, Label = "before")]
    public class Model : IModel { public string Name { get; set; } = ""; public int Count { get; set; } public unsafe delegate* unmanaged[Cdecl]<int, int> Function; }
    public interface IModel { int Count { get; } }
    public class ShapeAttribute : Attribute {
        public Type Target { get; }
        public int[] Values { get; }
        public string Label { get; set; } = "";
        public ShapeAttribute(Type target, params int[] values) { Target = target; Values = values; }
    }
}
'@ -ErrorAction Stop
    New-ComparisonFixture -Path $script:differencePath -Source @'
#nullable enable
using System;
[assembly: System.Reflection.AssemblyMetadata("Fixture", "after")]
namespace ComparisonFixture {
    public sealed class Api {
        public const int Limit = 2;
        protected const int ProtectedLimit = 2;
        private const int PrivateLimit = 2;
        public long Value { get; set; }
        public int Calculate(int value) => value + 2;
        public int LongBody(int value) {
            value = Math.Abs(value + 101);
            value = Math.Abs(value + 2);
            value = Math.Abs(value + 3);
            value = Math.Abs(value + 4);
            value = Math.Abs(value + 5);
            value = Math.Abs(value + 6);
            value = Math.Abs(value + 7);
            value = Math.Abs(value + 8);
            value = Math.Abs(value + 9);
            value = Math.Abs(value + 10);
            value = Math.Abs(value + 11);
            value = Math.Abs(value + 112);
            return value;
        }
        public string Calculate(string value) => value;
        public void Signature(long value) { }
        public event Action<int> Changed { add { } remove { } }
        public T Create<T>(int count = 2) where T : IDisposable, new() => new T();
        public System.Threading.Tasks.Task<Model[]> Fetch(string filter = "")
            => System.Threading.Tasks.Task.FromResult(Array.Empty<Model>());
        public (int Id, string Label) Pair() => (1, "one");
        public void Update(ref int count, out string text, params string[] tags) { text = "after"; }
        public void Log() { Console.WriteLine("added reference"); }
        public void Added() { }
        private int Secret() => 2;
        public class Nested { public int Read() => 2; }
    }
    public class AddedType { }
    internal class InternalApi { public const int Limit = 2; }
    public enum Option { First = 2 }
    public delegate long Handler(int value);
    [Shape(typeof(int), 1, 3, Label = "after")]
    public class Model : IModel { public required string? Name { get; init; } public long Count { get; set; } public bool Active { get; set; } public unsafe delegate* unmanaged[Cdecl]<int, long> Function; }
    public interface IModel { long Count { get; } }
    public class ShapeAttribute : Attribute {
        public Type Target { get; }
        public int[] Values { get; }
        public string Label { get; set; } = "";
        public ShapeAttribute(Type target, params int[] values) { Target = target; Values = values; }
    }
}
'@ -ErrorAction Stop
}

Describe 'Compare-Assembly' {
    It 'Preserves selected method names and tokens for fresh and cached type-change expansion' {
        $change = Compare-Assembly $script:referencePath $script:differencePath -ErrorAction Stop | Where-Object Identity -EQ 'T:ComparisonFixture.Api'
        $fresh = $change | Expand-Type -MethodName Calculate -Metadata -NoCache -ErrorAction Stop
        $first = $change | Expand-Type -MethodName Calculate -Metadata -ErrorAction Stop
        $cached = $change | Expand-Type -MethodName Calculate -Metadata -ErrorAction Stop
        foreach ($result in @($fresh, $first, $cached)) {
            $result.MethodNames | Should -Be @('Calculate', 'Calculate')
            $result.MetadataTokens.Count | Should -Be 2
            $result.Source | Should -BeExactly $fresh.Source
        }
    }

    It 'Refreshes comparison expansion within one pipeline after DLL replacement with NoCache <noCache>' -ForEach @(
        @{ noCache = $false }
        @{ noCache = $true }
    ) {
        $root = Join-Path $TestDrive ([guid]::NewGuid().ToString('N'))
        $baseline = Join-Path $root 'old/Library.dll'
        $target = Join-Path $root 'current/Library.dll'
        $replacement = Join-Path $root 'replacement/Library.dll'
        New-ComparisonFixture $baseline 'public class ReloadApi { public const int Version = 1; public int Read() => 1; }'
        New-ComparisonFixture $target 'public class ReloadApi { public const int Version = 2; public int Read() => 2; }'
        New-ComparisonFixture $replacement 'public class ReloadApi { public const int Version = 3; public int Read() => 3; public int Added() => 4; }'
        $typeChange = Compare-Assembly $baseline $target -ErrorAction Stop | Where-Object Identity -EQ 'T:ReloadApi'
        $results = @(& {
            $typeChange
            Copy-Item -LiteralPath $replacement -Destination $target -Force
            $typeChange
            Compare-Assembly $baseline $target -ErrorAction Stop | Where-Object Identity -EQ 'M:ReloadApi.Added'
        } | Expand-Type -Metadata -NoCache:$noCache -ErrorAction Stop)
        $results.Count | Should -Be 3
        $results[0].Source | Should -Match 'return 2;'
        $results[1].Source | Should -Match 'return 3;'
        $results[2].Source | Should -Match 'return 4;'
        $results[2].MethodNames | Should -Contain Added
    }

    It 'Preserves a caller-owned decompiler across replacements within one pipeline' {
        $root = Join-Path $TestDrive ([guid]::NewGuid().ToString('N'))
        $baseline = Join-Path $root 'old/Library.dll'
        $target = Join-Path $root 'current/Library.dll'
        $replacement = Join-Path $root 'replacement/Library.dll'
        New-ComparisonFixture $baseline 'public class ReloadApi { public const int Version = 1; public int Read() => 1; }'
        New-ComparisonFixture $target 'public class ReloadApi { public const int Version = 2; public int Read() => 2; }'
        New-ComparisonFixture $replacement 'public class ReloadApi { public const int Version = 3; public int Read() => 3; }'
        $change = Compare-Assembly $baseline $target -ErrorAction Stop | Where-Object Identity -EQ 'T:ReloadApi'
        $decompiler = New-Decompiler $target -ErrorAction Stop
        $results = @(& {
            $change
            Copy-Item -LiteralPath $replacement -Destination $target -Force
            $change
        } | Expand-Type -Decompiler $decompiler -Metadata -ErrorAction Stop)
        $results.Count | Should -Be 2
        $results[0].Source | Should -Match 'return 2;'
        $results[1].Source | Should -BeExactly $results[0].Source
        ($change | Expand-Type -Metadata -NoCache -ErrorAction Stop).Source | Should -Match 'return 3;'
        $decompiler.DecompileTypeAsString([ICSharpCode.Decompiler.TypeSystem.FullTypeName]::new('ReloadApi')) | Should -Match 'return 2;'
    }

    It 'Exposes metadata-based declaration targets without diagnostic pointers' {
        $changes = @(Compare-Assembly $script:referencePath $script:differencePath -ErrorAction Stop)
        $type = $changes | Where-Object Identity -EQ 'T:ComparisonFixture.Api'
        $removed = $type.Differences | Where-Object { $_.ChangeKind -eq 'Removed' -and $_.FullName -eq 'ComparisonFixture.Api.Signature(System.Int32)' }
        $removed.EntityKind | Should -BeOfType ([ISpy.Models.ISpyEntityKind])
        $removed.EntityKind | Should -Be Method
        $removed.Change | Should -BeOfType ([ISpy.Models.ISpyContractChange])
        $removed.Change | Should -Be Declaration
        $removed.DeclaringType | Should -BeOfType ([ISpy.Models.ISpyTypeReference])
        $removed.DeclaringType.FullName | Should -Be 'ComparisonFixture.Api'
        $removed.PSObject.Properties.Name | Should -Not -Contain Path
        $removed.FullName | Should -Not -Match '^/|^M:'
        $json = $removed | ConvertTo-Json -Depth 30 -EnumsAsStrings | ConvertFrom-Json
        $json.EntityKind | Should -Be Method
        $json.Change | Should -Be Declaration
        $json.PSObject.Properties.Name | Should -Not -Contain Path
        $json.Before.Parameters[0].Type.FullName | Should -Be 'System.Int32'
        $diagnostic = (Compare-Assembly $script:referencePath $script:differencePath -IncludeMetadata -ErrorAction Stop |
            Where-Object Identity -EQ 'T:ComparisonFixture.Api').Differences |
            Where-Object FullName -EQ $removed.FullName
        $diagnostic.Path | Should -Be '/Members/M:ComparisonFixture.Api.Signature(System.Int32)'
        $diagnostic.Before.Identity | Should -Be $removed.Before.Identity
    }

    It 'Exposes typed parameter targets consistently in member and aggregate differences' {
        $changes = @(Compare-Assembly $script:referencePath $script:differencePath -ErrorAction Stop)
        $member = $changes | Where-Object Identity -EQ 'M:ComparisonFixture.Api.Create``1(System.Int32)'
        $difference = $member.Differences | Where-Object Change -EQ DefaultValue
        $difference.EntityKind | Should -Be Parameter
        $difference.Target | Should -BeOfType ([ISpy.Models.ISpyParameterTarget])
        $difference.Target.Name | Should -Be count
        $difference.Target.Position | Should -Be 0
        $difference.Before | Should -BeOfType ([int])
        $difference.Before | Should -Be 1
        $difference.After | Should -Be 2
        $difference.FullName | Should -Be 'ComparisonFixture.Api.Create``1(System.Int32)'
        $aggregate = ($changes | Where-Object Identity -EQ 'T:ComparisonFixture.Api').Differences |
            Where-Object { $_.FullName -eq $difference.FullName -and $_.Change -eq 'DefaultValue' }
        $aggregate.Target.Name | Should -Be count
        $aggregate.Target.Position | Should -Be 0
        $json = $difference | ConvertTo-Json -Depth 30 -EnumsAsStrings | ConvertFrom-Json
        $json.Target.Name | Should -Be count
        $json.Target.Position | Should -Be 0
        $json.Change | Should -Be DefaultValue
    }

    It 'Displays member differences as concise signatures while retaining typed metadata' {
        $changes = @(Compare-Assembly -IncludeMetadata $script:referencePath $script:differencePath -ErrorAction Stop)
        $type = $changes | Where-Object Identity -EQ 'T:ComparisonFixture.Api'
        $removed = $type.Differences | Where-Object Path -EQ '/Members/M:ComparisonFixture.Api.Signature(System.Int32)'
        $added = $type.Differences | Where-Object Path -EQ '/Members/M:ComparisonFixture.Api.Signature(System.Int64)'
        $removed.Before.ToString() | Should -BeExactly 'void Signature(int value)'
        $added.After.ToString() | Should -BeExactly 'void Signature(long value)'
        $display = @($removed, $added) | Format-List * | Out-String
        $display | Should -Match 'void Signature\(int value\)'
        $display | Should -Not -Match 'ISpyMemberSnapshot \{|GenericArguments ='
        $table = @($removed, $added) | Out-String -Width 120
        $table | Should -Match '(?m)^ChangeKind\s+EntityKind\s+Change\s+Before\s+After\s+FullName'
        $table | Should -Match '(?m)^Removed\s+Method\s+Declaration\s+void Signature'
        $table | Should -Match '(?m)^Added\s+Method\s+Declaration\s+void Signature'
        $removed.ToString() | Should -BeExactly 'Removed Declaration: void Signature(int value)'
        $added.ToString() | Should -BeExactly 'Added Declaration: void Signature(long value)'
        $summary = $type | Format-List * | Out-String -Width 120
        $summary | Should -Not -Match 'ISpyValueChange \{'
        $removed.Before.DeclaringType.FullName | Should -Be 'ComparisonFixture.Api'
        $json = $removed.Before | ConvertTo-Json -Depth 30 | ConvertFrom-Json
        $json.Identity | Should -Be 'M:ComparisonFixture.Api.Signature(System.Int32)'
        $json.Type.FullName | Should -Be 'System.Void'
        $json.Parameters[0].Type.FullName | Should -Be 'System.Int32'
    }

    It 'Returns no changes for an identical assembly with IncludeSource=<includeSource>' -ForEach @(
        @{ includeSource = $false }
        @{ includeSource = $true }
    ) {
        @(Compare-Assembly -IncludeMetadata $script:referencePath $script:referencePath -IncludeSource:$includeSource -ErrorAction Stop).Count | Should -Be 0
    }

    It 'Reports exact member additions, removals and body changes without changing an untouched overload' {
        $changes = @(Get-Item $script:differencePath | Compare-Assembly -IncludeMetadata -ReferencePath $script:referencePath -IncludeSource -ErrorAction Stop)
        $method = $changes | Where-Object Identity -EQ 'M:ComparisonFixture.Api.Calculate(System.Int32)'
        $method.ChangeKind | Should -Be 'Modified'
        $method.Before.Source | Should -Match 'value \+ 1'
        $method.After.Source | Should -Match 'value \+ 2'
        @($changes | Where-Object Identity -EQ 'M:ComparisonFixture.Api.Calculate(System.String)').Count | Should -Be 0
        ($changes | Where-Object Identity -EQ 'M:ComparisonFixture.Api.Removed').ChangeKind | Should -Be 'Removed'
        ($changes | Where-Object Identity -EQ 'M:ComparisonFixture.Api.Added').ChangeKind | Should -Be 'Added'
        ($changes | Where-Object Identity -EQ 'T:ComparisonFixture.RemovedType').ChangeKind | Should -Be 'Removed'
        ($changes | Where-Object Identity -EQ 'T:ComparisonFixture.AddedType').ChangeKind | Should -Be 'Added'
        ($changes | Where-Object Identity -EQ 'M:ComparisonFixture.Api.Signature(System.Int32)').ChangeKind | Should -Be 'Removed'
        ($changes | Where-Object Identity -EQ 'M:ComparisonFixture.Api.Signature(System.Int64)').ChangeKind | Should -Be 'Added'
        ($changes | Where-Object Identity -EQ 'M:ComparisonFixture.Api.Nested.Read').ChangeKind | Should -Be 'Modified'
        $method.ReferencePath | Should -Be $script:referencePath
        $method.DifferencePath | Should -Be $script:differencePath
        $method | Should -BeOfType ISpy.Models.ISpyAssemblyChange
        $loadedLocations = @([AppDomain]::CurrentDomain.GetAssemblies() | Where-Object { -not $_.IsDynamic } | ForEach-Object Location)
        $loadedLocations | Should -Not -Contain $script:referencePath
        $loadedLocations | Should -Not -Contain $script:differencePath
    }

    It 'Detects changes to type headers, constants, enums, properties and delegates' {
        $changes = @(Compare-Assembly -IncludeMetadata $script:referencePath $script:differencePath -ErrorAction Stop)
        foreach ($identity in @('T:ComparisonFixture.Api', 'F:ComparisonFixture.Api.Limit', 'F:ComparisonFixture.Option.First', 'P:ComparisonFixture.Api.Value', 'T:ComparisonFixture.Handler', 'E:ComparisonFixture.Api.Changed')) {
            ($changes | Where-Object Identity -EQ $identity).ChangeKind | Should -Be 'Modified'
        }
        ($changes | Where-Object Identity -EQ 'T:ComparisonFixture.Api').After.IsSealed | Should -BeTrue
        ($changes | Where-Object Identity -EQ 'P:ComparisonFixture.Api.Value').After.Type.FullName | Should -Be 'System.Int64'
        ($changes | Where-Object Identity -EQ 'F:ComparisonFixture.Api.Limit').After.ConstantValue | Should -Be 2
    }

    It 'Reports assembly attributes and added dependency references' {
        $changes = @(Compare-Assembly -IncludeMetadata $script:referencePath $script:differencePath -IncludeSource -ErrorAction Stop)
        $attributes = $changes | Where-Object Identity -EQ 'A:Attributes'
        $attributes.Before.Source | Should -Match '"Fixture", "before"'
        $attributes.After.Source | Should -Match '"Fixture", "after"'
        ($changes | Where-Object Identity -EQ 'R:System.Console').ChangeKind | Should -Be 'Added'
    }

    It 'Defaults to public API and includes implementation details only with IncludeAll using source mode <includeSource>' -ForEach @(
        @{ includeSource = $false }
        @{ includeSource = $true }
    ) {
        $all = @(Compare-Assembly -IncludeMetadata $script:referencePath $script:differencePath -IncludeAll -IncludeSource:$includeSource -ErrorAction Stop)
        $public = @(Compare-Assembly -IncludeMetadata $script:referencePath $script:differencePath -IncludeSource:$includeSource -ErrorAction Stop)
        $explicitDefault = @(Compare-Assembly -IncludeMetadata $script:referencePath $script:differencePath -IncludeAll:$false -IncludeSource:$includeSource -ErrorAction Stop)
        $explicitDefault.Identity | Should -Be $public.Identity
        @($all | Where-Object PublicOnly).Count | Should -Be 0
        @($public | Where-Object { -not $_.PublicOnly }).Count | Should -Be 0
        $all.Identity | Should -Contain 'F:ComparisonFixture.Api.PrivateLimit'
        $all.Identity | Should -Contain 'T:ComparisonFixture.InternalApi'
        $public.Identity | Should -Not -Contain 'F:ComparisonFixture.Api.PrivateLimit'
        $public.Identity | Should -Not -Contain 'T:ComparisonFixture.InternalApi'
        $public.Identity | Should -Not -Contain 'F:ComparisonFixture.InternalApi.Limit'
        $public.Identity | Should -Not -Contain 'M:ComparisonFixture.Api.Secret'
        $public.Identity | Should -Contain 'M:ComparisonFixture.Api.Create``1(System.Int32)'
        $public.Identity | Should -Contain 'F:ComparisonFixture.Api.ProtectedLimit'
        $api = $public | Where-Object Identity -EQ 'T:ComparisonFixture.Api'
        $api.After.Members.Keys | Should -Not -Contain 'F:ComparisonFixture.Api.PrivateLimit'
        if ($includeSource) {
            $public.Identity | Should -Contain 'M:ComparisonFixture.Api.Calculate(System.Int32)'
            $all.Identity | Should -Contain 'M:ComparisonFixture.Api.Secret'
            $public.Identity | Should -Contain 'M:ComparisonFixture.Api.Nested.Read'
        }
    }

    It 'Exposes typed signatures, defaults, generic constraints and recursive output types' {
        $changes = @(Compare-Assembly -IncludeMetadata $script:referencePath $script:differencePath -IncludeSource -ErrorAction Stop)
        $create = $changes | Where-Object Identity -EQ 'M:ComparisonFixture.Api.Create``1(System.Int32)'
        $create.ChangeKind | Should -BeOfType ISpy.Models.ISpyChangeKind
        $create.Before.Parameters[0].DefaultValue | Should -Be 1
        $create.After.Parameters[0].DefaultValue | Should -BeOfType int
        $create.After.Parameters[0].DefaultValue | Should -Be 2
        $create.After.Parameters[0].HasDefaultValue | Should -BeTrue
        $create.Before.GenericParameters[0].HasReferenceTypeConstraint | Should -BeTrue
        $constraint = @($create.Differences | Where-Object EntityKind -EQ GenericParameter)
        $constraint.Count | Should -BeGreaterThan 0
        $constraint[0].Target | Should -BeOfType ([ISpy.Models.ISpyGenericParameterTarget])
        $constraint[0].Target.Name | Should -Be T
        $constraint[0].Target.Position | Should -Be 0
        $constraint[0].Change | Should -Be Constraints
        $create.After.GenericParameters[0].TypeConstraints.FullName | Should -Contain 'System.IDisposable'
        $defaultChange = $create.Differences | Where-Object Path -EQ '/Parameters/0/DefaultValue'
        $defaultChange.Before | Should -Be 1
        $defaultChange.After | Should -Be 2
        $fetch = $changes | Where-Object Identity -EQ 'M:ComparisonFixture.Api.Fetch(System.String)'
        $fetch.After.Type.FullName | Should -Be 'System.Threading.Tasks.Task'
        $fetch.After.Type.GenericArguments[0].Kind.ToString() | Should -Be 'Array'
        $fetch.After.Type.GenericArguments[0].ElementType.FullName | Should -Be 'ComparisonFixture.Model'
        $fetch.After.Type.GenericArguments[0].ElementType.DefinitionIdentity | Should -Be 'T:ComparisonFixture.Model'
        $fetch.After.Type.GenericArguments[0].ArrayRank | Should -Be 1
        $fetch.Before.Parameters[0].Type.Nullability.ToString() | Should -Be 'Nullable'
        $fetch.After.Parameters[0].Type.Nullability.ToString() | Should -Be 'NotNullable'
        $tuple = $changes | Where-Object Identity -EQ 'M:ComparisonFixture.Api.Pair'
        $tuple.After.Type.TupleElements[1].Name | Should -Be 'Label'
        $update = $changes | Where-Object Identity -EQ 'M:ComparisonFixture.Api.Update(System.Int32@,System.String@,System.String[])'
        $update.After.Parameters[0].ReferenceKind.ToString() | Should -Be 'Ref'
        $update.After.Parameters[1].ReferenceKind.ToString() | Should -Be 'Out'
        $update.After.Parameters[2].IsParams | Should -BeTrue
    }

    It 'Exposes model shapes, accessors and typed attribute arguments' {
        $changes = @(Compare-Assembly -IncludeMetadata $script:referencePath $script:differencePath -ErrorAction Stop)
        $model = $changes | Where-Object Identity -EQ 'T:ComparisonFixture.Model'
        $model.After | Should -BeOfType ISpy.Models.ISpyTypeSnapshot
        $model.After.Members['P:ComparisonFixture.Model.Count'].Type.FullName | Should -Be 'System.Int64'
        $model.After.BaseTypes.DefinitionIdentity | Should -Contain 'T:ComparisonFixture.IModel'
        $function = $model.After.Members['F:ComparisonFixture.Model.Function'].Type.FunctionPointer
        $function.ReturnType.FullName | Should -Be 'System.Int64'
        $function.ParameterTypes[0].FullName | Should -Be 'System.Int32'
        $function.CallingConvention.GetType().IsEnum | Should -BeTrue
        $name = $model.After.Members['P:ComparisonFixture.Model.Name']
        $name.Type.Nullability.ToString() | Should -Be 'Nullable'
        $name.Attributes.Type.FullName | Should -Contain 'System.Runtime.CompilerServices.RequiredMemberAttribute'
        ($name.Accessors | Where-Object Name -EQ 'set_Name').IsInitOnly | Should -BeTrue
        $model.Differences.Path | Should -Contain '/Members/P:ComparisonFixture.Model.Count/Type/FullName'
        ($model.Differences | Where-Object Path -EQ '/Members/P:ComparisonFixture.Model.Active').ChangeKind | Should -Be 'Added'
        $attribute = $model.After.Attributes | Where-Object { $_.Type.FullName -eq 'ComparisonFixture.ShapeAttribute' }
        $attribute.ConstructorArguments[0].Value | Should -BeOfType ISpy.Models.ISpyTypeReference
        $attribute.ConstructorArguments[0].Value.FullName | Should -Be 'System.Int32'
        $attribute.ConstructorArguments[1].Value[1].Value | Should -Be 3
        ($attribute.NamedArguments | Where-Object Name -EQ 'Label').Value | Should -Be 'after'
    }

    It 'Defaults to metadata and includes source-only changes only when requested' {
        $source = @(Compare-Assembly -IncludeMetadata $script:referencePath $script:differencePath -IncludeSource -ErrorAction Stop)
        $method = $source | Where-Object Identity -EQ 'M:ComparisonFixture.Api.Calculate(System.Int32)'
        $method.HasSourceChanges | Should -BeTrue
        $method.HasMetadataChanges | Should -BeFalse
        $method.Differences.Path | Should -Be '/Source'
        $method.Differences.Change | Should -Be Source
        $metadata = @(Compare-Assembly -IncludeMetadata $script:referencePath $script:differencePath -ErrorAction Stop)
        $metadata.Identity | Should -Not -Contain 'M:ComparisonFixture.Api.Calculate(System.Int32)'
        $metadata.Identity | Should -Contain 'P:ComparisonFixture.Api.Value'
        @($metadata | Where-Object { $_.HasSourceChanges -or $_.Before.Source -or $_.After.Source }).Count | Should -Be 0
        ($metadata | Select-Object -First 1).Mode.ToString() | Should -Be 'MetadataOnly'
        @($metadata | Where-Object SourceDiff).Count | Should -Be 0
        @(Compare-Assembly -IncludeMetadata $script:referencePath $script:differencePath -IncludeSource:$false).Count | Should -Be $metadata.Count
        (Get-Command Compare-Assembly).Parameters.ContainsKey('MetadataOnly') | Should -BeFalse
    }

    It 'Serializes structured changes for tools without truncating metadata or turning defaults into strings' {
        $changes = @(Compare-Assembly -IncludeMetadata $script:referencePath $script:differencePath -ErrorAction Stop)
        $json = ConvertTo-Json -InputObject $changes -Depth 50 -EnumsAsStrings -WarningAction Stop
        $parsed = ConvertFrom-Json -InputObject $json -Depth 100
        $create = $parsed | Where-Object Identity -EQ 'M:ComparisonFixture.Api.Create``1(System.Int32)'
        $create.SchemaVersion | Should -Be 2
        $create.ChangeKind | Should -Be 'Modified'
        $create.After.Parameters[0].DefaultValue | Should -Be 2
        $create.After.Parameters[0].DefaultValue | Should -Not -BeOfType string
        $model = $parsed | Where-Object Identity -EQ 'T:ComparisonFixture.Model'
        $model.After.Members.'P:ComparisonFixture.Model.Name'.Type.Nullability | Should -Be 'Nullable'
        $model.After.Members.'P:ComparisonFixture.Model.Active'.Type.FullName | Should -Be 'System.Boolean'
        $model.Differences.Path | Should -Contain '/Members/P:ComparisonFixture.Model.Count/Type/FullName'
    }

    It 'Keeps pipeline comparisons independent and orders identities deterministically' {
        $first = @(Compare-Assembly -IncludeMetadata $script:referencePath $script:differencePath -ErrorAction Stop)
        $batch = @($script:referencePath, $script:differencePath | Compare-Assembly -IncludeMetadata -ReferencePath $script:referencePath -ErrorAction Stop)
        ($batch.Identity -join '|') | Should -Be ($first.Identity -join '|')
        ($batch.Identity -join '|') | Should -Be (($batch.Identity | Sort-Object -CaseSensitive) -join '|')
        @($script:differencePath, $script:differencePath | Compare-Assembly -IncludeMetadata -ReferencePath $script:referencePath).Count | Should -Be ($first.Count * 2)
    }

    It 'Renders unified diffs with signed lines, context and separate hunks' {
        $changes = @(Compare-Assembly -IncludeMetadata $script:referencePath $script:differencePath -IncludeSource -ErrorAction Stop)
        $method = $changes | Where-Object Identity -EQ 'M:ComparisonFixture.Api.LongBody(System.Int32)'
        $diff = $method.SourceDiff
        $diff | Should -BeOfType ISpy.Models.ISpySourceDiff
        $diff.IsCoarse | Should -BeFalse
        $diff.Hunks.Count | Should -Be 2
        $diff.UnifiedDiff | Should -Match '(?m)^--- a/M:ComparisonFixture.Api.LongBody\(System.Int32\)$'
        $diff.UnifiedDiff | Should -Match '(?m)^\+\+\+ b/M:ComparisonFixture.Api.LongBody\(System.Int32\)$'
        $diff.UnifiedDiff | Should -Match '(?m)^@@ -\d+,\d+ \+\d+,\d+ @@$'
        $diff.UnifiedDiff | Should -Match '(?m)^-.*Math\.Abs\s*\(value \+ 1\)'
        $diff.UnifiedDiff | Should -Match '(?m)^\+.*Math\.Abs\s*\(value \+ 101\)'
        $diff.UnifiedDiff | Should -Match '(?m)^ .*Math\.Abs\s*\(value \+ 2\)'
        $rendered = $method | Out-String -Width 180
        $rendered | Should -Match '(?m)^--- a/'
        $rendered | Should -Match '(?m)^\+\+\+ b/'
        $method.After.Parameters[0].Type.FullName | Should -Be 'System.Int32'
        $parsed = $method | ConvertTo-Json -Depth 50 -EnumsAsStrings -WarningAction Stop | ConvertFrom-Json -Depth 100
        $parsed.SourceDiff.Hunks[0].Lines.Kind | Should -Contain 'Removed'
        $parsed.SourceDiff.Hunks[0].Lines.Kind | Should -Contain 'Added'
    }

    It 'Produces patches that reconstruct new declarations including pure additions and removals' {
        $changes = @(Compare-Assembly -IncludeMetadata $script:referencePath $script:differencePath -IncludeSource -ErrorAction Stop)
        $patches = @($changes | Where-Object SourceDiff)
        $patches.Count | Should -BeGreaterThan 0
        ($changes | Where-Object Identity -EQ 'M:ComparisonFixture.Api.Added').SourceDiff.ReferenceLabel | Should -Be '/dev/null'
        ($changes | Where-Object Identity -EQ 'M:ComparisonFixture.Api.Removed').SourceDiff.DifferenceLabel | Should -Be '/dev/null'
        ($changes | Where-Object Identity -EQ 'M:ComparisonFixture.Api.Added').SourceDiff.Hunks[0].ReferenceStart | Should -Be 0
        ($changes | Where-Object Identity -EQ 'M:ComparisonFixture.Api.Removed').SourceDiff.Hunks[0].DifferenceCount | Should -Be 0
        foreach ($change in $patches) {
            $oldLines = @(if (-not [string]::IsNullOrEmpty($change.Before.Source)) { $change.Before.Source.TrimEnd("`n") -split '\r?\n' })
            $newLines = @(if (-not [string]::IsNullOrEmpty($change.After.Source)) { $change.After.Source.TrimEnd("`n") -split '\r?\n' })
            $rebuilt = [System.Collections.Generic.List[string]]::new()
            $oldIndex = 0
            foreach ($hunk in $change.SourceDiff.Hunks) {
                $hunkStart = if ($hunk.ReferenceCount -eq 0) { $hunk.ReferenceStart } else { $hunk.ReferenceStart - 1 }
                while ($oldIndex -lt $hunkStart) { $rebuilt.Add($oldLines[$oldIndex++]) }
                $removedCount = 0
                $addedCount = 0
                foreach ($line in $hunk.Lines) {
                    if ($line.Kind -ne 'Added') {
                        $line.Text | Should -BeExactly $oldLines[$oldIndex]
                        $line.ReferenceLine | Should -Be ($oldIndex + 1)
                        $oldIndex++
                        $removedCount++
                    }
                    else { $line.ReferenceLine | Should -BeNullOrEmpty }
                    if ($line.Kind -ne 'Removed') {
                        $line.DifferenceLine | Should -Be ($rebuilt.Count + 1)
                        $rebuilt.Add($line.Text)
                        $addedCount++
                    }
                    else { $line.DifferenceLine | Should -BeNullOrEmpty }
                }
                $removedCount | Should -Be $hunk.ReferenceCount
                $addedCount | Should -Be $hunk.DifferenceCount
            }
            while ($oldIndex -lt $oldLines.Count) { $rebuilt.Add($oldLines[$oldIndex++]) }
            ($rebuilt -join "`n") | Should -BeExactly ($newLines -join "`n") -Because $change.Identity
        }
        @($changes | Where-Object { -not $_.HasSourceChanges -and $null -ne $_.SourceDiff }).Count | Should -Be 0
    }

    It 'Bounds diff memory for unrelated large method bodies while preserving the complete replacement' {
        $beforeBody = (1..800 | ForEach-Object { 'value = System.Math.Abs(value + {0});' -f $_ }) -join "`n"
        $afterBody = (10001..10800 | ForEach-Object { 'value = System.Math.Abs(value + {0});' -f $_ }) -join "`n"
        $beforePath = Join-Path $TestDrive 'wide-before.dll'
        $afterPath = Join-Path $TestDrive 'wide-after.dll'
        New-ComparisonFixture -Path $beforePath -Source "namespace WideFixture { public class Api { public int Work(int value) { $beforeBody return value; } } }"
        New-ComparisonFixture -Path $afterPath -Source "namespace WideFixture { public class Api { public int Work(int value) { $afterBody return value; } } }"
        $method = Compare-Assembly -IncludeMetadata $beforePath $afterPath -IncludeSource -ErrorAction Stop |
            Where-Object Identity -EQ 'M:WideFixture.Api.Work(System.Int32)'
        $method.SourceDiff.IsCoarse | Should -BeTrue
        $method.SourceDiff.Hunks.Count | Should -Be 1
        $lines = $method.SourceDiff.Hunks[0].Lines
        @($lines | Where-Object Kind -EQ 'Removed').Count | Should -Be 800
        @($lines | Where-Object Kind -EQ 'Added').Count | Should -Be 800
        (($lines | Where-Object Kind -NE 'Removed').Text -join "`n") | Should -BeExactly $method.After.Source.TrimEnd("`n")
        (($lines | Where-Object Kind -NE 'Added').Text -join "`n") | Should -BeExactly $method.Before.Source.TrimEnd("`n")
    }

    It 'Pipes changes to source inspection using the correct version without loading either assembly' {
        $changes = @(Compare-Assembly -IncludeMetadata $script:referencePath $script:differencePath -ErrorAction Stop)
        $create = $changes | Where-Object Identity -EQ 'M:ComparisonFixture.Api.Create``1(System.Int32)'
        $source = $create | Expand-Type -Metadata -ErrorAction Stop
        $source.AssemblyPath | Should -Be $script:differencePath
        $source.Source | Should -Match 'count = 2'
        $source.MethodNames | Should -Contain 'Create'
        $source.MetadataTokens.Count | Should -Be 1
        ($create | Get-AssemblyInfo -ErrorAction Stop).FilePath | Should -Be $script:differencePath
        $removed = $changes | Where-Object Identity -EQ 'M:ComparisonFixture.Api.Removed'
        ($removed | Expand-Type -Metadata -ErrorAction Stop).AssemblyPath | Should -Be $script:referencePath
        $model = $changes | Where-Object Identity -EQ 'T:ComparisonFixture.Model'
        ($model | Expand-Type -ErrorAction Stop) | Should -Match 'public long Count'
        $locations = @([AppDomain]::CurrentDomain.GetAssemblies() | Where-Object { -not $_.IsDynamic } | ForEach-Object Location)
        $locations | Should -Not -Contain $script:referencePath
        $locations | Should -Not -Contain $script:differencePath
    }

    It 'Fails with a stable error and no success output for an invalid assembly' {
        $invalid = Join-Path $TestDrive 'invalid.dll'
        Set-Content -LiteralPath $invalid -Value 'not a PE file'
        { Compare-Assembly -IncludeMetadata $script:referencePath $invalid -ErrorAction Stop } | Should -Throw -ErrorId 'AssemblyComparisonFailed,ISpy.Cmdlets.CompareAssemblyCmdlet'
        $failures = @()
        @(Compare-Assembly -IncludeMetadata $script:referencePath $invalid -ErrorAction SilentlyContinue -ErrorVariable failures).Count | Should -Be 0
        $failures.Count | Should -BeGreaterThan 0
        $batch = @($invalid, $script:differencePath | Compare-Assembly -IncludeMetadata -ReferencePath $script:referencePath -ErrorAction SilentlyContinue)
        $batch.Identity | Should -Contain 'M:ComparisonFixture.Api.Added'
    }

    It 'Provides authored help and examples' {
        $help = Get-Help Compare-Assembly -Full
        $help.Description.Text | Should -Not -BeNullOrEmpty
        $help.Examples.Example.Count | Should -BeGreaterThan 1
    }
}
