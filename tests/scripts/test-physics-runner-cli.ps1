param([string]$OutputDir)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
Push-Location (Join-Path $PSScriptRoot '../..')
try {
    if (!$OutputDir) {
        $OutputDir = "artifacts/physics/cli-$(Get-Date -Format 'yyyyMMdd-HHmmssfff')"
    }
    $OutputDir = [IO.Path]::GetFullPath($OutputDir, (Get-Location).Path)
    if (Test-Path -LiteralPath $OutputDir) { throw "Output directory already exists: $OutputDir" }

    dotnet build tools/physics-runner/Runner -c Release
    if ($LASTEXITCODE -ne 0) { throw 'Runner build failed' }
    $runner = 'tools/physics-runner/Runner/bin/Release/net8.0/physics-runner.dll'
    $fixture = Join-Path $OutputDir 'scenarios with spaces'
    New-Item -ItemType Directory -Path $fixture | Out-Null
    @'
{"id":"cli_probe","duration":0.1,"driver":{"type":"timeline","keys":[{"t":0}]},"checks":[{"metric":"max_speed_kmh","min":0}]}
'@ | Set-Content -LiteralPath (Join-Path $fixture 'probe.json')

    $cases = [System.Collections.Generic.List[object]]::new()
    function Add-Rejection([string]$name, [string[]]$options, [string]$diagnostic) {
        $cases.Add(@{ Name = $name; Options = $options; Diagnostic = $diagnostic })
    }

    Add-Rejection typo @('--onyl', '__unknown__') "Unknown argument '--onyl'"
    Add-Rejection positional @('extra') "Unknown argument 'extra'"
    $numeric = '--max-launch-gear', '--body-hz', '--body-zeta', '--contact-hz', '--contact-zeta'
    foreach ($option in @('--only', '--out', '--scenarios', '--feel') + $numeric) {
        Add-Rejection "$option-missing" @($option) "$option requires a value"
        Add-Rejection "$option-next-flag" @($option, '--no-multi') "$option requires a value"
        Add-Rejection "$option-empty" @($option, ' ') "$option requires a value"
    }
    foreach ($option in $numeric) {
        foreach ($value in 'abc', 'NaN', 'Infinity', '1e999', '-1', '1,5') {
            Add-Rejection "$option-$value" @($option, $value) "$option requires"
        }
    }
    foreach ($option in '--body-hz', '--contact-hz', '--max-launch-gear') {
        Add-Rejection "$option-zero" @($option, '0') "$option requires"
    }
    Add-Rejection gear-overflow @('--max-launch-gear', '2147483648') '--max-launch-gear requires a positive integer'
    Add-Rejection gear-outside-box @('--max-launch-gear', '999') '--max-launch-gear must name a forward gear'
    Add-Rejection gear-golden @('--max-launch-gear', '1', '--update-golden') 'cannot be used with --update-golden'
    foreach ($option in '--body-hz', '--body-zeta', '--contact-hz', '--contact-zeta') {
        Add-Rejection "$option-golden" @($option, '1', '--update-golden') 'cannot be used with --update-golden'
    }
    foreach ($option in '--no-coupling-contact', '--elastic-landing') {
        Add-Rejection "$option-golden" @($option, '--update-golden') 'cannot be used with --update-golden'
    }
    Add-Rejection orphan-feel @('--feel', 'config.json') '--feel requires --input-feel'
    foreach ($mode in '--bench', '--robustness', '--update-golden') {
        Add-Rejection "$mode-typo" @($mode, '--onyl') "Unknown argument '--onyl'"
    }

    $inputDir = Join-Path $OutputDir 'invalid-input-feel'
    $touchDir = Join-Path $OutputDir 'invalid-touch-evidence'
    Add-Rejection input-typo @('--input-feel', $inputDir, '--onyl') "Unknown argument '--onyl'"
    Add-Rejection input-missing-feel @('--input-feel', $inputDir, '--feel') '--feel requires a value'
    Add-Rejection input-next-flag @('--input-feel', $inputDir, '--feel', '--bench') '--feel requires a value'
    Add-Rejection touch-typo @('--touch-evidence', $touchDir, '--onyl') "Unknown argument '--onyl'"
    Add-Rejection input-default-typo @('--input-feel', '--onyl') "Unknown argument '--onyl'"
    Add-Rejection touch-default-typo @('--touch-evidence', '--onyl') "Unknown argument '--onyl'"

    $rejectedDir = Join-Path $OutputDir 'rejected'
    $stdout = Join-Path $OutputDir 'stdout.txt'
    $stderr = Join-Path $OutputDir 'stderr.txt'
    foreach ($case in $cases) {
        $options = $case.Options
        & dotnet $runner --scenarios $fixture --no-multi --out $rejectedDir @options 1> $stdout 2> $stderr
        $exitCode = $LASTEXITCODE
        $diagnostic = ([string](Get-Content -Raw -LiteralPath $stderr)).Trim()
        if ($exitCode -ne 2 -or (Get-Item -LiteralPath $stdout).Length -ne 0 -or
            !$diagnostic.Contains($case.Diagnostic) -or $diagnostic.Contains([Environment]::NewLine)) {
            throw "$($case.Name): expected exit 2, empty stdout and '$($case.Diagnostic)'; got exit $exitCode and '$diagnostic'"
        }
        foreach ($dir in $rejectedDir, $inputDir, $touchDir) {
            if (Test-Path -LiteralPath $dir) { throw "$($case.Name): unexpected output directory $dir" }
        }
        "PASS $($case.Name) exit=$exitCode artifacts=0 stderr=$diagnostic"
    }

    $valid = Join-Path $OutputDir 'valid result'
    $options = @('--body-hz', '4.0', '--body-zeta', '0', '--contact-hz', '5e0', '--contact-zeta', '0.3',
        '--no-coupling-contact', '--elastic-landing')
    $result = & dotnet $runner --scenarios $fixture --only cli_probe --out $valid --no-multi @options
    if ($LASTEXITCODE -ne 0 -or $result -notcontains 'ALL 1 SCENARIOS PASSED (1 checks)' -or
        !(Test-Path -LiteralPath (Join-Path $valid 'cli_probe.csv')) -or
        !(Test-Path -LiteralPath (Join-Path $valid 'summary.md'))) {
        throw "Valid scenario invocation failed: $result"
    }
    "PASS valid scenario exit=0 artifacts=2"
    "$($cases.Count) invalid invocations rejected"
}
finally {
    Pop-Location
}
