BeforeAll { $script:repositoryRoot = Split-Path $PSScriptRoot -Parent }
Describe 'Release preparation' {
    Context 'Dependency repository fallback' {
        BeforeEach {
            $script:savedModulePath = $env:PSModulePath
            $script:dependencyRestored = $false
            Mock Import-Module {} -ParameterFilter { $Name -eq 'Microsoft.PowerShell.PSResourceGet' }
            Mock Import-PowerShellDataFile { @{ FixtureBuildTool = '1.0.0' } } -ParameterFilter { $Path -like '*requirements.psd1' }
            Mock Get-PSResourceRepository {
                if ($Name -eq 'pwsh.gallery') {
                    [pscustomobject]@{ Uri = [uri]'https://pwsh.gallery/index.json'; Priority = 1; Trusted = $true }
                }
                else { [pscustomobject]@{ Priority = 50 } }
            }
            Mock Get-Module {
                if ($script:dependencyRestored) {
                    [pscustomobject]@{ Path = 'restored/FixtureBuildTool.psd1'; Version = [version]'1.0.0'; PrivateData = @{ PSData = @{} } }
                }
            } -ParameterFilter { $ListAvailable -and $FullyQualifiedName[0].Name -eq 'FixtureBuildTool' }
        }
        AfterEach { $env:PSModulePath = $script:savedModulePath }

        It 'Falls back to PSGallery after a terminating mirror error' {
            Mock Save-PSResource {
                if ($Repository -eq 'pwsh.gallery') { throw 'Mirror network outage' }
                $script:dependencyRestored = $true
            }
            $paths = @(& (Join-Path $script:repositoryRoot '.github/Install-BuildDependencies.ps1'))
            $paths | Should -Be @('restored/FixtureBuildTool.psd1')
            Should -Invoke Save-PSResource -Times 1 -Exactly -ParameterFilter { $Repository -eq 'pwsh.gallery' -and $Version -eq '[1.0.0,)' }
            Should -Invoke Save-PSResource -Times 1 -Exactly -ParameterFilter { $Repository -eq 'PSGallery' -and $Version -eq '[1.0.0,)' }
        }

        It 'Does not contact PSGallery when the mirror restores successfully' {
            Mock Save-PSResource { $script:dependencyRestored = $true }
            @(& (Join-Path $script:repositoryRoot '.github/Install-BuildDependencies.ps1')) | Should -Be @('restored/FixtureBuildTool.psd1')
            Should -Invoke Save-PSResource -Times 1 -Exactly -ParameterFilter { $Repository -eq 'pwsh.gallery' }
            Should -Invoke Save-PSResource -Times 0 -Exactly -ParameterFilter { $Repository -eq 'PSGallery' }
        }

        It 'Tries PSGallery when a restore returns without an installed module' {
            Mock Save-PSResource { if ($Repository -eq 'PSGallery') { $script:dependencyRestored = $true } }
            @(& (Join-Path $script:repositoryRoot '.github/Install-BuildDependencies.ps1')) | Should -Be @('restored/FixtureBuildTool.psd1')
            Should -Invoke Save-PSResource -Times 1 -Exactly -ParameterFilter { $Repository -eq 'PSGallery' }
        }

        It 'Reports both repository errors when all restore attempts fail' {
            Mock Save-PSResource { throw "$Repository unavailable" }
            { & (Join-Path $script:repositoryRoot '.github/Install-BuildDependencies.ps1') } |
                Should -Throw -ExpectedMessage '*FixtureBuildTool*1.0.0*pwsh.gallery unavailable*PSGallery unavailable*'
            Should -Invoke Save-PSResource -Times 1 -Exactly -ParameterFilter { $Repository -eq 'pwsh.gallery' }
            Should -Invoke Save-PSResource -Times 1 -Exactly -ParameterFilter { $Repository -eq 'PSGallery' }
        }
    }

    It 'Accepts newer installed build tools above the configured minimum' {
        $moduleRoot = Join-Path $TestDrive 'modules'
        $modulePath = Join-Path $moduleRoot 'InvokeBuild/999.0.0'
        New-Item $modulePath -ItemType Directory -Force | Out-Null
        Set-Content (Join-Path $modulePath 'InvokeBuild.psm1') '# Metadata-only version selection fixture.'
        Set-Content (Join-Path $modulePath 'InvokeBuild.psd1') "@{ RootModule='InvokeBuild.psm1'; ModuleVersion='999.0.0'; GUID='7158ab90-52d3-4fda-886b-42ca0e3c9c35' }"
        $savedPath = $env:PSModulePath
        try {
            $env:PSModulePath = $moduleRoot + [IO.Path]::PathSeparator + $env:PSModulePath
            $paths = @(& (Join-Path $script:repositoryRoot '.github/Install-BuildDependencies.ps1'))
            $selected = $paths | Where-Object { [IO.Path]::GetFileName($_) -eq 'InvokeBuild.psd1' }
            $selected | Should -Be (Join-Path $modulePath 'InvokeBuild.psd1')
        }
        finally { $env:PSModulePath = $savedPath }
    }

    It 'Parses managed workflows and their embedded PowerShell' {
        $requirements = Import-PowerShellDataFile (Join-Path $script:repositoryRoot 'requirements.psd1')
        Import-Module Microsoft.PowerShell.PlatyPS -MinimumVersion $requirements.'Microsoft.PowerShell.PlatyPS'
        $directory = Join-Path $script:repositoryRoot '.github/workflows'
        foreach ($file in Get-ChildItem $directory -Filter '*.yml') {
            $yaml = [YamlDotNet.RepresentationModel.YamlStream]::new()
            $reader = [IO.StringReader]::new([IO.File]::ReadAllText($file.FullName))
            try { $yaml.Load($reader) } finally { $reader.Dispose() }
            $yaml.Documents.Count | Should -Be 1
            $root = $yaml.Documents[0].RootNode
            $jobs = $root.Children[[YamlDotNet.RepresentationModel.YamlScalarNode]::new('jobs')]
            @($jobs.Children.Keys | ForEach-Object Value) | Should -Not -Contain native
            foreach ($job in $jobs.Children.Values) {
                $stepsKey = [YamlDotNet.RepresentationModel.YamlScalarNode]::new('steps')
                if (-not $job.Children.ContainsKey($stepsKey)) { continue }
                foreach ($step in $job.Children[$stepsKey].Children) {
                    $runKey = [YamlDotNet.RepresentationModel.YamlScalarNode]::new('run')
                    if (-not $step.Children.ContainsKey($runKey)) { continue }
                    $parseErrors = @()
                    $tokens = @()
                    [void][Management.Automation.Language.Parser]::ParseInput($step.Children[$runKey].Value, [ref]$tokens, [ref]$parseErrors)
                    $parseErrors.Count | Should -Be 0 -Because "$($file.Name) must contain valid PowerShell"
                }
            }
            if ($file.Name -eq 'validate.yml') {
                $job = $jobs.Children[[YamlDotNet.RepresentationModel.YamlScalarNode]::new('validate')]
                $strategy = $job.Children[[YamlDotNet.RepresentationModel.YamlScalarNode]::new('strategy')]
                $matrix = $strategy.Children[[YamlDotNet.RepresentationModel.YamlScalarNode]::new('matrix')]
                $platforms = $matrix.Children[[YamlDotNet.RepresentationModel.YamlScalarNode]::new('os')].Children.Value
                foreach ($platform in @('windows-latest', 'ubuntu-latest', 'macos-latest')) { $platforms | Should -Contain $platform }
            }
        }
    }

    It 'Selects minor and build versions above stable gallery versions' {
        $script = Join-Path $script:repositoryRoot '.github/Get-NextReleaseVersion.ps1'
        (& $script -Version 0.6.0 -PublishedVersion @('0.6.3', '0.8.0-preview1', '0.6.2+commit') -Increment Build).ToString() | Should -Be '0.6.4'
        (& $script -Version 0.6.0 -PublishedVersion @('0.7.8') -Increment Minor).ToString() | Should -Be '0.8.0'
        (& $script -Version 0.6.0 -PublishedVersion @() -Increment Minor).ToString() | Should -Be '0.7.0'
    }
    It 'Changes only the module version and honors WhatIf' {
        $path = Join-Path $TestDrive 'Example.psd1'
        $source = "@{`n ModuleVersion = '0.6.0'`n Description = 'retain me'`n}`n"
        Set-Content $path $source -NoNewline
        $script = Join-Path $script:repositoryRoot '.github/Set-ModuleVersion.ps1'
        & $script -Version 0.7.0 -Path $path -WhatIf
        [IO.File]::ReadAllText($path) | Should -BeExactly $source
        & $script -Version 0.7.0 -Path $path
        [IO.File]::ReadAllText($path) | Should -BeExactly ($source.Replace("'0.6.0'", "'0.7.0'"))
    }
    It 'Rejects missing duplicate and unexpected release assets' {
        $path = Join-Path $TestDrive 'assets'
        New-Item $path -ItemType Directory | Out-Null
        $script = Join-Path $script:repositoryRoot '.github/Get-ReleaseAssets.ps1'
        { & $script -Version 0.7.0 -Path $path } | Should -Throw
        $package = New-Item (Join-Path $path 'ISpy.0.7.0.nupkg') -ItemType File
        (& $script -Version 0.7.0 -Path $path).FullName | Should -Be $package.FullName
        New-Item (Join-Path $path 'unexpected.zip') -ItemType File | Out-Null
        { & $script -Version 0.7.0 -Path $path } | Should -Throw
        Remove-Item -LiteralPath (Join-Path $path 'unexpected.zip')
        $nested = New-Item (Join-Path $path 'nested') -ItemType Directory
        New-Item (Join-Path $nested.FullName 'ISpy.0.7.0.nupkg') -ItemType File | Out-Null
        { & $script -Version 0.7.0 -Path $path } | Should -Throw
    }
}
