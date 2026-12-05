BeforeAll {
    Import-Module ([IO.Path]::Combine($PSScriptRoot, '..', 'output', 'ISpy.psd1')) -ErrorAction Stop
    $script:assembly = [System.Web.HttpUtility].Assembly
    $script:assemblyPath = $script:assembly.Location
}

Describe 'Assembly pipeline binding' {
    It 'Resolves supported runtime and metadata inputs consistently' {
        $inputs = @(
            $script:assemblyPath
            (Get-Item $script:assemblyPath)
            $script:assembly
            [System.Web.HttpUtility]
            ([System.Web.HttpUtility].GetMethod('HtmlEncode', [type[]]@([string])))
            $script:assembly.ManifestModule
            (Get-AssemblyInfo $script:assemblyPath)
            (Get-Type -Path $script:assemblyPath -NamePattern 'HttpUtility')
            [pscustomobject]@{ FilePath = $script:assemblyPath }
        )
        foreach ($candidate in $inputs) {
            $info = $candidate | Get-AssemblyInfo -ErrorAction Stop
            $info.FilePath | Should -Be $script:assemblyPath
            $info.Name | Should -Be 'System.Web.HttpUtility'
            @($candidate | Get-Dependency -ErrorAction Stop).Name | Should -Contain 'System.Runtime'
            ($candidate | New-Decompiler -ErrorAction Stop).TypeSystem.MainModule.AssemblyName | Should -Be 'System.Web.HttpUtility'
        }
    }

    It 'Enumerates an assembly object and rejects unsupported Get-Type input' {
        @($script:assembly | Get-Type -NamePattern 'HttpUtility' -ErrorAction Stop).FullName | Should -Contain 'System.Web.HttpUtility'
        { 42 | Get-Type -ErrorAction Stop } | Should -Throw -ErrorId 'TypeEnumerationFailed,ISpy.Cmdlets.GetTypeCmdlet'
    }

    It 'Binds binary commands and module objects to their implementing assemblies' {
        $command = Get-Command Get-Item
        ($command | Get-AssemblyInfo -ErrorAction Stop).FilePath | Should -Be $command.ImplementingType.Assembly.Location
        $module = Get-Module ISpy
        ($module | Get-AssemblyInfo -ErrorAction Stop).FilePath | Should -Be $module.Path
    }

    It 'Reads target framework from assembly attributes and reports no managed entry point on a library' {
        $info = Get-Module ISpy | Get-AssemblyInfo -ErrorAction Stop
        $info.TargetFramework | Should -Be '.NETCoreApp,Version=v10.0'
        $info.HasEntryPoint | Should -BeFalse
    }

    It 'Accepts assembly objects for source and export commands and honors WhatIf' {
        $source = $script:assembly | Get-DecompiledSource -TypeName 'System.Web.HttpUtility' -ErrorAction Stop
        $source.TypeName | Should -Be 'System.Web.HttpUtility'
        $source.Success | Should -BeTrue
        $destination = Join-Path $TestDrive 'export'
        $script:assembly | Export-DecompiledSource -OutputPath $destination -TypeNames 'System.Web.HttpUtility' -WhatIf
        Test-Path $destination | Should -BeFalse
    }
}
