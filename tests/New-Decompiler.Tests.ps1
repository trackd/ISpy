BeforeAll {
	if (-not (Get-Module ISpy)) {
		Import-Module ([IO.Path]::Combine($PSScriptRoot, '..', 'output', 'ISpy.psd1'))
	}
	# Use a small local assembly for fast decompiler creation
	$Script:TestAssembly = [IO.Path]::Combine($PSScriptRoot, '..', 'output', 'netstandard2.0', 'ICSharpCode.Decompiler.dll')
}

Describe 'New-Decompiler cmdlet' {
    It 'Preserves caller settings when creating or expanding with a decompiler' {
        $settings = [ICSharpCode.Decompiler.DecompilerSettings]::new()
        $settings.LoadInMemory = $false
        $settings.ShowXmlDocumentation = $false
        $decompiler = New-Decompiler -Path $Script:TestAssembly -DecompilerSettings $settings -ErrorAction Stop
        $settings.LoadInMemory | Should -BeFalse
        [object]::ReferenceEquals($settings, $decompiler.Settings) | Should -BeFalse
        $source = [Math]::Truncate | Expand-Type -Settings $settings -IncludeXml -ErrorAction Stop
        $source | Should -Not -BeNullOrEmpty
        $settings.LoadInMemory | Should -BeFalse
        $settings.ShowXmlDocumentation | Should -BeFalse
    }
	It 'New-Decompiler_GivenPath_ReturnsDecompilerInstance' {
		$decompiler = New-Decompiler -Path $Script:TestAssembly

		$decompiler | Should -Not -BeNull
		$decompiler.GetType().FullName | Should -Match 'CSharpDecompiler'
	}

	It 'New-Decompiler_InvalidPath_Throws' {
		{ New-Decompiler -Path 'NonExistent-DoesNotExist.dll' -ErrorAction Stop } | Should -Throw
	}
    It "Should have Help and examples" {
        $help = Get-Help New-Decompiler -Full
        $help.Synopsis | Should -Not -BeNullOrEmpty
        $help.examples.example.Count | Should -BeGreaterThan 1
    }
}
