BeforeAll {
    Import-Module ([IO.Path]::Combine($PSScriptRoot, '..', 'output', 'ISpy.psd1')) -ErrorAction Stop
    $script:newline = [Environment]::NewLine
    $script:method = [Math].GetMethod('Truncate', [type[]]@([double]))
}

Describe 'Source output processing' {
    It 'Filters directives without removing using statements or changing body whitespace' {
        $source = " `r`nusing System;`nglobal using static System.Math;`r`nusing Alias = Example.Type;`nusing var stream = Open();`nusing (var lease = Open())`n`tExecute();`r`n`r`n"
        $actual = [ISpy.Utilities.SourceOutputFactory]::CreateFromTypeName($source, 'Example.Type', 'unused.dll', $null, '.cs', $false)
        $expected = @('using var stream = Open();', 'using (var lease = Open())', "`tExecute();") -join $script:newline
        [string]$actual | Should -BeExactly $expected
        $actual.PSChildName | Should -Be 'Type.cs'
    }

    It 'Preserves leading blank lines and directives when requested and removes trailing blank lines' {
        $source = "`n using Example; `r`n`tclass Type { }`n`u{2003}`n"
        $actual = [ISpy.Utilities.SourceOutputFactory]::CreateFromTypeName($source, 'Example.Type', 'unused.dll', $null, '.cs', $true)
        [string]$actual | Should -BeExactly (@('', ' using Example; ', "`tclass Type { }") -join $script:newline)
    }

    It 'Adds a method header once and can derive the namespace without a type name' {
        $source = "using System;`r`nnamespace Example;`npublic class Type { }`n"
        $explicit = [ISpy.Utilities.SourceOutputFactory]::CreateFromTypeName($source, 'Example.Type', 'unused.dll', $script:method, '.cs', $false)
        [string]$explicit | Should -BeExactly (@('// Example.Type', '', 'namespace Example;', 'public class Type { }') -join $script:newline)
        $existing = [ISpy.Utilities.SourceOutputFactory]::CreateFromTypeName([string]$explicit, 'Example.Type', 'unused.dll', $script:method, '.cs', $false)
        [string]$existing | Should -BeExactly ([string]$explicit)
        $inferred = [ISpy.Utilities.SourceOutputFactory]::CreateFromTypeName($source, $null, 'unused.dll', $script:method, '.cs', $false)
        [string]$inferred | Should -BeExactly (@('// Example', '', 'namespace Example;', 'public class Type { }') -join $script:newline)
    }

    It 'Preserves empty-input and whitespace-only header behavior' {
        [string][ISpy.Utilities.SourceOutputFactory]::CreateFromTypeName('', 'Example.Type', 'unused.dll', $script:method, '.cs', $true) | Should -BeExactly ''
        [string][ISpy.Utilities.SourceOutputFactory]::CreateFromTypeName("using System;`n ", 'Example.Type', 'unused.dll', $script:method, '.cs', $false) | Should -BeExactly ''
        [string][ISpy.Utilities.SourceOutputFactory]::CreateFromTypeName(" `n`t", 'Example.Type', 'unused.dll', $script:method, '.cs', $true) | Should -BeExactly '// Example.Type'
    }

    It 'Preserves embedded lone carriage returns and public filename derivation' {
        $actual = [ISpy.Utilities.SourceOutputFactory]::CreateFromTypeName("value`rpart`nnext`r`n", 'Example.Outer+Inner', 'unused.dll', $null, '.cs', $true)
        [string]$actual | Should -BeExactly ("value`rpart" + $script:newline + 'next')
        [ISpy.Utilities.SourceOutputFactory]::GetFileBaseNameFromTypeName('Example.Outer+Inner') | Should -Be 'Outer+Inner'
        [ISpy.Utilities.SourceOutputFactory]::GetFileBaseNameFromTypeName('Type') | Should -Be 'Type'
        [ISpy.Utilities.SourceOutputFactory]::GetFileBaseNameFromTypeName($null) | Should -Be 'decompiled'
    }

    It 'Sanitizes filename segments without changing extension or fallback behavior' {
        $invalid = [string]::new([IO.Path]::GetInvalidFileNameChars())
        $name = $invalid + 'First' + $invalid + $invalid + 'Second' + $invalid
        [ISpy.Utilities.SourceOutputFactory]::Create('source', $name, '.custom').PSChildName | Should -Be 'First_Second.custom'
        [ISpy.Utilities.SourceOutputFactory]::Create('source', $invalid).PSChildName | Should -Be '.cs'
        [ISpy.Utilities.SourceOutputFactory]::CreateFromTypeName('source', 'Example.').PSChildName | Should -Be 'decompiled.cs'
        $longName = 'Segment' * 100
        [ISpy.Utilities.SourceOutputFactory]::CreateFromTypeName('source', ('Example.' + $longName)).PSChildName | Should -Be ($longName + '.cs')
    }

    It 'Preserves interior directive removal and normalized large bodies' {
        $source = "using System;`r`nnamespace Example;`r`n`r`n" + ("    Execute();`r`n" * 1000) + "using Alias = Example.Type;`n    Last();`n `n"
        $expected = "namespace Example;$script:newline$script:newline" + (("    Execute();" + $script:newline) * 1000) + '    Last();'
        [string][ISpy.Utilities.SourceOutputFactory]::CreateFromTypeName($source, 'Example.Type', 'unused.dll', $null, '.cs', $false) |
            Should -BeExactly $expected
    }
}
