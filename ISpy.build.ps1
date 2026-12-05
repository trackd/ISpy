#! /usr/bin/pwsh
#Requires -Version 7.4 -Module InvokeBuild
param(
    [string]$Configuration = 'Release',
    [switch]$SkipHelp,
    [switch]$SkipTests
)

$modulename = [System.IO.Path]::GetFileName($PSCommandPath) -replace '\.build\.ps1$'

$script:folders = @{
    ModuleName       = $modulename
    ProjectRoot      = $PSScriptRoot
    SourcePath       = Join-Path $PSScriptRoot 'src'
    OutputPath       = Join-Path $PSScriptRoot 'output'
    ModuleSourcePath = Join-Path $PSScriptRoot 'module'
    DocsPath         = Join-Path $PSScriptRoot 'docs' 'en-US'
    TestPath         = Join-Path $PSScriptRoot 'tests'
    CsprojPath       = Join-Path $PSScriptRoot 'src' "$modulename.csproj"
}

task Clean {
    $workspacePath = [IO.Path]::GetFullPath($folders.ProjectRoot)
    $outputPath = [IO.Path]::GetFullPath($folders.OutputPath)
    if ($outputPath -ne [IO.Path]::Combine($workspacePath, 'output')) { throw 'Refusing to clean outside the module output directory.' }
    if (Test-Path $folders.OutputPath) {
        Remove-Item -LiteralPath $outputPath -Recurse -Force -ErrorAction Stop
    }
    New-Item -Path $folders.OutputPath -ItemType Directory -Force | Out-Null
}

task Build {
    if (-not (Test-Path $folders.CsprojPath)) {
        Write-Warning 'C# project not found, skipping Build'
        return
    }

    $ModuleFile = Get-Module (Join-Path $script:folders.ProjectRoot 'module' "$($script:folders.ModuleName).psd1") -ListAvailable
    [xml]$csproj = Get-Content -Path $folders.CsprojPath -Raw
    $frameworks = $csproj.
    SelectNodes('//TargetFramework | //TargetFrameworks').
    '#text'.
    Split(';', [StringSplitOptions]::RemoveEmptyEntries)

    $dotnetArgs = @(
        'publish'
        $folders.CsprojPath
        '--configuration', $Configuration
        '--nologo'
        '--verbosity', 'minimal'
        ('-p:Version={0}' -f $ModuleFile.Version.ToString())
    )

    foreach ($fwork in $frameworks) {
        exec { dotnet @dotnetArgs --framework $fwork --output (Join-Path $folders.OutputPath $fwork) }
    }
}
task ModuleFiles {
    if (Test-Path $folders.ModuleSourcePath) {
        Get-ChildItem -Path $folders.ModuleSourcePath -File | Copy-Item -Destination $folders.OutputPath -Force
    }
    else {
        Write-Warning "Module directory not found at: $($folders.ModuleSourcePath)"
    }
}

task GenerateHelp -if (-not $SkipHelp) {
    if (-not (Test-Path $folders.DocsPath)) {
        Write-Warning "Documentation path not found at: $($folders.DocsPath)"
        return
    }
    $requirements = Import-PowerShellDataFile (Join-Path $PSScriptRoot 'requirements.psd1')
    Import-Module Microsoft.PowerShell.PlatyPS -MinimumVersion $requirements.'Microsoft.PowerShell.PlatyPS' -ErrorAction Stop

    $modulePath = Join-Path $folders.OutputPath ($folders.ModuleName + '.psd1')
    if (-not (Test-Path $modulePath)) {
        Write-Warning "Module manifest not found at: $modulePath. Skipping help generation."
        return
    }

    Import-Module $modulePath -Force

    # Authored Markdown is the source of truth; help generation must not rewrite it.
    $helpOutputPath = Join-Path $folders.OutputPath 'en-US'
    New-Item -Path $helpOutputPath -ItemType Directory -Force | Out-Null

    $allCommandHelp = Get-ChildItem -Path $folders.DocsPath -Filter '*.md' -Recurse -File |
        Where-Object { $_.Name -ne "$($folders.ModuleName).md" } |
        Import-MarkdownCommandHelp

    if ($allCommandHelp.Count -gt 0) {
        $tempOutputPath = Join-Path $helpOutputPath 'temp'
        Export-MamlCommandHelp -CommandHelp $allCommandHelp -OutputFolder $tempOutputPath -Force | Out-Null

        $generatedFile = Get-ChildItem -Path $tempOutputPath -Filter '*.xml' -Recurse -File | Select-Object -First 1
        if ($generatedFile) {
            Move-Item -Path $generatedFile.FullName -Destination $helpOutputPath -Force
        }
        Remove-Item -Path $tempOutputPath -Recurse -Force -ErrorAction SilentlyContinue
    }
}

task Test -if (-not $SkipTests) {
    if (-not (Test-Path $folders.TestPath)) {
        Write-Warning "Test directory not found at: $($folders.TestPath)"
        return
    }
    $requirements = Import-PowerShellDataFile (Join-Path $PSScriptRoot 'requirements.psd1')
    Import-Module Pester -MinimumVersion $requirements.Pester -ErrorAction Stop
    $pesterConfig = New-PesterConfiguration
    # $pesterConfig.Output.Verbosity = 'Detailed'
    $pesterConfig.Run.Path = $folders.TestPath
    $pesterConfig.Run.Throw = $true
    $pesterConfig.Run.PassThru = $true
    $pesterConfig.TestResult.Enabled = $true
    $pesterConfig.TestResult.OutputPath = Join-Path $PSScriptRoot 'artifacts/test-results/pester.xml'
    New-Item (Join-Path $PSScriptRoot 'artifacts/test-results') -ItemType Directory -Force | Out-Null
    $pesterConfig.Debug.WriteDebugMessages = $false
    $result = Invoke-Pester -Configuration $pesterConfig
    if ($result.TotalCount -eq 0) { throw 'No tests were discovered.' }
}

task Package {
    $requirements = Import-PowerShellDataFile (Join-Path $PSScriptRoot 'requirements.psd1')
    Import-Module Microsoft.PowerShell.PSResourceGet -MinimumVersion $requirements.'Microsoft.PowerShell.PSResourceGet'
    $manifestPath = Join-Path $folders.OutputPath 'ISpy.psd1'
    $manifest = Test-ModuleManifest $manifestPath -ErrorAction Stop
    $expectedVersion = (Get-Module (Join-Path $folders.ModuleSourcePath 'ISpy.psd1') -ListAvailable).Version
    if ($manifest.Version -ne $expectedVersion) { throw 'Built and source manifest versions differ.' }
    $packagePath = Join-Path $PSScriptRoot 'artifacts/packages'
    New-Item $packagePath -ItemType Directory -Force | Out-Null
    Compress-PSResource -Path $folders.OutputPath -DestinationPath $packagePath -PassThru -ErrorAction Stop
}

task CleanAfter {
    if ($script:folders.OutputPath -and (Test-Path $script:folders.OutputPath)) {
        Get-ChildItem -Path $script:folders.OutputPath -File -Recurse |
            Where-Object { $_.Extension -in @('.pdb', '.json') } |
            Remove-Item -Force -ErrorAction Ignore
    }
}


task All -Jobs Clean, Build, ModuleFiles, GenerateHelp, CleanAfter, Test
task BuildAndTest -Jobs Build, ModuleFiles, GenerateHelp, CleanAfter, Test
