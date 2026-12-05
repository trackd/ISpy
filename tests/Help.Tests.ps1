BeforeAll {
    Import-Module ([IO.Path]::Combine($PSScriptRoot, '..', 'output', 'ISpy.psd1')) -ErrorAction Stop
}

Describe 'Exported command help' {
    It 'Does not document parameters that the command no longer accepts' {
        foreach ($command in Get-Command -Module ISpy -CommandType Cmdlet) {
            $help = Get-Help $command.Name -Full
            foreach ($parameter in $help.Parameters.Parameter) {
                $parameter.Name | Should -BeIn $command.Parameters.Keys -Because "$($command.Name) help must only describe accepted parameters"
            }

            $markdownPath = Join-Path $PSScriptRoot '..' 'docs' 'en-US' "$($command.Name).md"
            $markdown = Get-Content -LiteralPath $markdownPath -Raw
            foreach ($heading in [regex]::Matches($markdown, '(?m)^### -(?<Name>\w+)\s*$')) {
                $heading.Groups['Name'].Value | Should -BeIn $command.Parameters.Keys -Because "$($command.Name) Markdown must only describe accepted parameters"
            }
        }
    }

    It 'Documents every exported command and parameter with explained examples' {
        $commands = @(Get-Command -Module ISpy -CommandType Cmdlet)
        $commands.Count | Should -Be 11
        $common = [System.Management.Automation.PSCmdlet]::CommonParameters +
            [System.Management.Automation.PSCmdlet]::OptionalCommonParameters
        foreach ($command in $commands) {
            $help = Get-Help $command.Name -Full
            $help.Synopsis.Trim() | Should -Not -Match "^$([regex]::Escape($command.Name))(\s|$)"
            ($help.Description.Text -join '') | Should -Not -BeNullOrEmpty
            @($help.Examples.Example).Count | Should -BeGreaterOrEqual 2
            foreach ($example in $help.Examples.Example) {
                if (-not [string]::IsNullOrWhiteSpace($example.Code)) {
                    ($example.Remarks.Text -join '').Trim() | Should -Not -BeNullOrEmpty
                }
                else {
                    # The installed PlatyPS exporter places fenced examples in introduction paragraphs.
                    $introduction = $example.Introduction.Text -join "`n"
                    $introduction | Should -Match '(?s)```(?:powershell)?\s+.+?```'
                    ($introduction -replace '(?s)```.*?```', '' -replace '\x80', '').Trim() | Should -Not -BeNullOrEmpty
                }
            }
            foreach ($name in $command.Parameters.Keys | Where-Object { $_ -notin $common }) {
                $parameter = $help.Parameters.Parameter | Where-Object Name -EQ $name
                ($parameter.Description.Text -join '').Trim() | Should -Not -BeNullOrEmpty -Because "$($command.Name) parameter $name needs help"
            }
        }
    }
}
