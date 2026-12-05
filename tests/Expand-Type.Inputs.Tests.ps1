BeforeAll {
    Import-Module ([IO.Path]::Combine($PSScriptRoot, '..', 'output', 'ISpy.psd1')) -ErrorAction Stop
    $script:method = [Math].GetMethod('Truncate', [type[]]@([double]))
}

Describe 'Expand-Type input and cache contracts' {
    It 'Preserves method identity across reflection, method groups, delegates and wrappers' {
        $inputs = @($script:method, [Math]::Truncate, $script:method.CreateDelegate([Func[double,double]]),
            [psobject]::AsPSObject($script:method), [pscustomobject]@{ Method = $script:method },
            [pscustomobject]@{ Value = $script:method })
        foreach ($candidate in $inputs) {
            $cached = @($candidate | Expand-Type -Metadata -ErrorAction Stop)
            $fresh = @($candidate | Expand-Type -Metadata -NoCache -ErrorAction Stop)
            $cached.Count | Should -Be $fresh.Count
            $cached[0].Source | Should -BeExactly $fresh[0].Source
            $cached[0].MethodNames | Should -Contain 'Truncate'
            $cached[0].MetadataTokens | Should -Contain $script:method.MetadataToken
        }
        $constructor = [Text.StringBuilder].GetConstructor([type[]]@())
        ($constructor | Expand-Type -Metadata).MetadataTokens | Should -Contain $constructor.MetadataToken
    }

    It 'Keeps returned metadata mutable without corrupting cached output and preserves pipeline multiplicity' {
        $first = $script:method | Expand-Type -Metadata
        $first.MethodNames[0] = 'changed'
        $first.MetadataTokens[0] = 0
        $first.Source = 'changed'
        $next = $script:method | Expand-Type -Metadata
        $next.MethodNames | Should -Contain 'Truncate'
        $next.MetadataTokens | Should -Contain $script:method.MetadataToken
        $next.Source | Should -Match 'Truncate'
        $batch = @(1..10 | ForEach-Object { $script:method } | Expand-Type -Metadata)
        $batch.Count | Should -Be 10
        @($batch | Where-Object { -not $_.Success }).Count | Should -Be 0
        [object]::ReferenceEquals($batch[0], $batch[1]) | Should -BeFalse
    }

    It 'Resolves constructed generic types, generic methods, nested enums and explicit method collections' {
        $type = [Nullable[int]] | Expand-Type -Metadata -ErrorAction Stop
        $definition = [Nullable[int]].GetGenericTypeDefinition() | Expand-Type -Metadata -ErrorAction Stop
        $type.Source | Should -BeExactly $definition.Source
        $type.Source | Should -Match 'Nullable<T>'
        $generic = [Linq.Enumerable].GetMethods() | Where-Object { $_.Name -eq 'Empty' -and $_.IsGenericMethodDefinition }
        $result = $generic.MakeGenericMethod([int]) | Expand-Type -Metadata -ErrorAction Stop
        $result.MethodNames | Should -Contain 'Empty'
        $result.Source | Should -Match 'Empty<T'
        ([Environment+SpecialFolder] | Expand-Type -Metadata -ErrorAction Stop).Source | Should -Match 'enum SpecialFolder'
        $collection = @(Expand-Type -InputObject @($script:method, [Math].GetMethod('Ceiling', [type[]]@([double]))) -Metadata)
        $collection.Count | Should -Be 1
        $collection[0].MethodNames | Should -Contain 'Truncate'
        $collection[0].MethodNames | Should -Contain 'Ceiling'
    }

    It 'Supports simultaneous runspaces without sharing mutable decompilers' {
        $modulePath = [IO.Path]::Combine($PSScriptRoot, '..', 'output', 'ISpy.psd1')
        $pool = [runspacefactory]::CreateRunspacePool(1, 3)
        $pool.Open()
        $jobs = @()
        try {
            $jobs = @(1..3 | ForEach-Object {
                $pipeline = [powershell]::Create()
                $pipeline.RunspacePool = $pool
                [void]$pipeline.AddScript('param($modulePath) Import-Module $modulePath; 1..4 | ForEach-Object { [Math]::IEEERemainder } | Expand-Type -Metadata -ErrorAction Stop').AddArgument($modulePath)
                [pscustomobject]@{ Pipeline = $pipeline; Handle = $pipeline.BeginInvoke() }
            })
            foreach ($job in $jobs) {
                $results = @($job.Pipeline.EndInvoke($job.Handle))
                $job.Pipeline.Streams.Error.Count | Should -Be 0
                $results.Count | Should -Be 4
                @($results | Where-Object { -not $_.Success }).Count | Should -Be 0
                $results[0].MethodNames | Should -Contain 'IEEERemainder'
                $results[0].Source | Should -BeExactly $results[3].Source
            }
        }
        finally {
            foreach ($job in $jobs) { $job.Pipeline.Dispose() }
            $pool.Dispose()
        }
    }

    It 'Honors caller settings changes and leaves supplied decompilers usable' {
        $settings = New-DecompilerSetting
        $settings.CSharpFormattingOptions.MethodBraceStyle = 'EndOfLine'
        $first = $script:method | Expand-Type -Settings $settings -Metadata
        $settings.CSharpFormattingOptions.MethodBraceStyle = 'NextLine'
        $second = $script:method | Expand-Type -Settings $settings -Metadata
        $first.Source | Should -Not -BeExactly $second.Source
        $decompiler = New-Decompiler $script:method.Module.FullyQualifiedName
        $a = $script:method | Expand-Type -Decompiler $decompiler -Metadata
        $b = $script:method | Expand-Type -Decompiler $decompiler -Metadata
        $a.Source | Should -BeExactly $b.Source
        $b.MethodNames | Should -Contain 'Truncate'
    }

    It 'Invalidates cached type source after a DLL replacement with preserved size and timestamp' {
        $target = Join-Path $TestDrive 'target.dll'
        $replacement = Join-Path $TestDrive 'replacement.dll'
        Add-Type -OutputAssembly $target -TypeDefinition 'namespace FreshTarget { public class Api { public int Read() { return 1; } } }'
        Add-Type -OutputAssembly $replacement -TypeDefinition 'namespace FreshTarget { public class Api { public int Read() { return 2; } } }'
        $maximumLength = [Math]::Max((Get-Item $target).Length, (Get-Item $replacement).Length)
        foreach ($file in @($target, $replacement)) {
            $stream = [IO.File]::OpenWrite($file)
            try { $stream.SetLength($maximumLength) } finally { $stream.Dispose() }
        }
        $batch = @(& {
            [pscustomobject]@{ Path = $target }
            $originalStamp = (Get-Item $target).LastWriteTimeUtc
            Copy-Item -LiteralPath $replacement -Destination $target -Force
            [IO.File]::SetLastWriteTimeUtc($target, $originalStamp)
            [pscustomobject]@{ Path = $target }
        } | Expand-Type -TypeName FreshTarget.Api -Metadata -NoCache -ErrorAction Stop)
        $batch.Count | Should -Be 2
        $batch[0].Source | Should -Match 'return 1;'
        $batch[1].Source | Should -Match 'return 2;'
        $first = $batch[0]
        $first.Source | Should -Match 'return 1;'
        $originalStamp = (Get-Item $target).LastWriteTimeUtc
        Copy-Item -LiteralPath $replacement -Destination $target -Force
        [IO.File]::SetLastWriteTimeUtc($target, $originalStamp)
        $next = Expand-Type -Path $target -TypeName FreshTarget.Api -Metadata
        $next.Source | Should -Match 'return 2;'
        $next.Source | Should -BeExactly (Expand-Type -Path $target -TypeName FreshTarget.Api -Metadata -NoCache).Source
    }

    It 'Invalidates dependent source and does not cache unresolved dependencies' {
        $directory = Join-Path $TestDrive 'dependencies'
        New-Item -ItemType Directory -Path $directory | Out-Null
        $original = Join-Path $directory 'original.dll'
        $replacement = Join-Path $directory 'replacement.dll'
        Add-Type -OutputAssembly $original -TypeDefinition 'namespace CacheDependency { public enum Option { Original = 1 } }'
        Add-Type -OutputAssembly $replacement -TypeDefinition 'namespace CacheDependency { public enum Option { Updated = 1 } }'
        $name = [Reflection.AssemblyName]::GetAssemblyName($original).Name
        $dependency = Join-Path $directory "$name.dll"
        Copy-Item -LiteralPath $original -Destination $dependency
        $references = @((Get-ChildItem (Join-Path $PSHOME 'ref/*.dll')).FullName) + $dependency
        $target = Join-Path $directory 'caller.dll'
        Add-Type -OutputAssembly $target -ReferencedAssemblies $references -TypeDefinition 'namespace CacheCaller { public class Api { public CacheDependency.Option Read() { return (CacheDependency.Option)1; } } }'
        $first = Expand-Type -Path $target -TypeName CacheCaller.Api -Metadata
        $first.Source | Should -Match 'Option.Original'
        Copy-Item -LiteralPath $replacement -Destination $dependency -Force
        [IO.File]::SetLastWriteTimeUtc($dependency, [DateTime]::UtcNow.AddSeconds(10))
        $second = Expand-Type -Path $target -TypeName CacheCaller.Api -Metadata
        $second.Source | Should -Match 'Option.Updated'
        Copy-Item -LiteralPath $original -Destination $dependency -Force
        $batch = @(& {
            [pscustomobject]@{ Path = $target }
            Copy-Item -LiteralPath $replacement -Destination $dependency -Force
            [pscustomobject]@{ Path = $target }
        } | Expand-Type -TypeName CacheCaller.Api -Metadata -NoCache -ErrorAction Stop)
        $batch.Count | Should -Be 2
        $batch[0].Source | Should -Match 'Option.Original'
        $batch[1].Source | Should -Match 'Option.Updated'
        $hidden = Join-Path $directory 'dependency.hidden'
        Move-Item -LiteralPath $dependency -Destination $hidden
        $unresolved = Expand-Type -Path $target -TypeName CacheCaller.Api -Metadata
        $unresolved.Source | Should -Not -Match 'Option.Updated'
        Move-Item -LiteralPath $hidden -Destination $dependency
        (Expand-Type -Path $target -TypeName CacheCaller.Api -Metadata).Source | Should -Match 'Option.Updated'
    }
}
