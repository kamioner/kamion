# Uruchom przez pwsh -NoProfile -File tests/scripts/test-pack-migration.ps1 [-Observe]
param([switch]$Observe)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
$repo = (Resolve-Path "$PSScriptRoot/../..").Path
$scriptPath = Join-Path $repo 'scripts/pack-migration.ps1'
$tokens = $null
$errors = $null
$ast = [System.Management.Automation.Language.Parser]::ParseFile($scriptPath, [ref]$tokens, [ref]$errors)
if ($errors.Count) { throw ($errors -join "`n") }

# Użyj pełnego punktu wejścia, podstawiając wyłącznie lokalny katalog pamięci.
$memory = $ast.Find({
    param($node)
    $node -is [System.Management.Automation.Language.AssignmentStatementAst] -and
        $node.Left.VariablePath.UserPath -eq 'mem'
}, $false)
if (-not $memory) { throw 'Nie znaleziono przypisania ścieżki pamięci.' }
$scriptText = $ast.Extent.Text
$scriptText = $scriptText.Substring(0, $memory.Extent.StartOffset) +
    '$mem = Join-Path $Repo "fixture-memory"' +
    $scriptText.Substring($memory.Extent.EndOffset)

$artifactRoot = [IO.Directory]::CreateDirectory((Join-Path $repo 'artifacts')).FullName
$scratch = [IO.Directory]::CreateDirectory((Join-Path $artifactRoot "test-pack-migration-$([guid]::NewGuid())")).FullName
$savedTemp = $env:TEMP

function Measure-Archive([string]$out, [string]$label, [bool]$nativeErrors = $false) {
    $output = & pwsh -NoProfile -File "$scratch/run.ps1" -Out $out -NativeErrors "$nativeErrors" 2>&1
    $code = $LASTEXITCODE
    $manifestPath = Join-Path $out 'MANIFEST.txt'
    $manifest = if (Test-Path -LiteralPath $manifestPath) { Get-Content -LiteralPath $manifestPath }
    $zip = Join-Path $out 'kamion-A-dane-male.zip'
    $entries = @()
    $hash = $null
    if (Test-Path -LiteralPath $zip) {
        $archive = [IO.Compression.ZipFile]::OpenRead($zip)
        try {
            $entries = @($archive.Entries | Where-Object Name | ForEach-Object { $_.FullName -replace '\\', '/' })
        }
        finally { $archive.Dispose() }
        $hash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash
    }

    $diagnostic = [regex]::Match(($output -join "`n"), "(?s)Robocopy \(kod (\d+)\), paczka 'A-dane-male', źródło\b.*?fixture-memory")
    $result = [pscustomobject]@{
        Code = $code
        Entries = $entries
        Hash = $hash
        ShaRows = @($manifest | Where-Object { $_ -match '^kamion-A-dane-male\.zip\s+.*[0-9A-F]{64}$' }).Count
        HashMatches = [bool]($hash -and ($manifest -match "$hash$"))
        Ready = [bool]($manifest -match '^GOTOWE ')
        Ok = [bool]("$output" -match 'OK .*kamion-A-dane-male\.zip')
        Diagnostic = $diagnostic.Success -and [int]$diagnostic.Groups[1].Value -ge 8
        Skipped = -not (Get-ChildItem -LiteralPath $out -Filter '*.zip' | Where-Object Name -Match '^kamion-[BC]-')
        TempClean = -not ((Get-ChildItem -LiteralPath $env:TEMP) -or
            (Get-ChildItem -LiteralPath $out -Force | Where-Object Name -NotIn 'MANIFEST.txt', 'kamion-A-dane-male.zip', 'NOWY-PC-KAMION.md'))
    }
    Write-Host ("{0} exit={1} pliki={2}/2 wpis_SHA256={3} zgodny_SHA256={4} GOTOWE={5} OK={6} diagnoza={7} B_C_pominiete={8} czysto={9}" -f
        $label, $result.Code, $entries.Count, $result.ShaRows, $result.HashMatches, $result.Ready,
        $result.Ok, $result.Diagnostic, $result.Skipped, $result.TempClean)
    Write-Host "  wpisy ZIP: $($entries -join ', ')"
    if ($result.Code) { Write-Host (($output | ForEach-Object ToString) -join "`n") }
    $result
}

try {
    foreach ($directory in 'scripts', 'docs/owner', 'Data/raw/refs', 'Data/raw/gugik', 'Data/raw/derived', 'fixture-memory', 'temp') {
        New-Item -ItemType Directory -Path (Join-Path $scratch $directory) | Out-Null
    }
    $env:TEMP = Join-Path $scratch 'temp'
    Set-Content -LiteralPath "$scratch/scripts/pack-migration.ps1" -Value $scriptText
    Set-Content -LiteralPath "$scratch/docs/owner/NOWY-PC-KAMION.md" -Value 'Instrukcja testowa.'
    Set-Content -LiteralPath "$scratch/Data/raw/refs/czytelny.txt" -Value 'Dane syntetyczne przed blokadą.'
    $lockPath = Join-Path $scratch 'fixture-memory/blokada.txt'
    Set-Content -LiteralPath $lockPath -Value 'Dane syntetyczne do zablokowania.'
    Set-Content -LiteralPath "$scratch/run.ps1" -Value @'
param([string]$Out, [string]$NativeErrors)
$PSStyle.OutputRendering = 'PlainText'
$PSNativeCommandUseErrorActionPreference = [bool]::Parse($NativeErrors)
& "$PSScriptRoot/scripts/pack-migration.ps1" -Out $Out -SkipDerived -SkipGugik
'@

    $success = Measure-Archive "$scratch/existing" 'sukces'
    $native = Measure-Archive "$scratch/native" 'sukces_native_errors' $true
    Set-Content -LiteralPath "$scratch/Data/raw/refs/czytelny.txt" -Value 'Dane syntetyczne po zmianie.'
    $lock = [IO.File]::Open($lockPath, 'Open', 'ReadWrite', 'None')
    try {
        $fresh = Measure-Archive "$scratch/fresh" 'blokada_nowa'
        $retry = Measure-Archive "$scratch/existing" 'blokada_ponowienie'
    } finally { $lock.Dispose() }
    $preserved = $success.Hash -and ($success.Hash -eq $retry.Hash)
    Write-Host "poprzedni_zip_zachowany=$preserved"
    $recovery = Measure-Archive "$scratch/existing" 'po_zwolnieniu_blokady'

    if (-not $Observe) {
        foreach ($result in $success, $native, $recovery) {
            if ($result.Code -ne 0 -or $result.Entries.Count -ne 2 -or
                'Data/raw/refs/czytelny.txt' -notin $result.Entries -or
                '_pamiec-claude/memory/blokada.txt' -notin $result.Entries -or
                $result.ShaRows -ne 1 -or -not ($result.HashMatches -and $result.Ready -and $result.Ok -and $result.Skipped -and $result.TempClean)) {
                throw 'Sukces powinien dać komplet dwóch plików, zgodny SHA-256 i pominąć B/C.'
            }
        }
        foreach ($result in $fresh, $retry) {
            if ($result.Code -eq 0 -or $result.ShaRows -or $result.Ready -or $result.Ok -or
                -not ($result.Diagnostic -and $result.Skipped -and $result.TempClean)) {
                throw 'Blokada powinna przerwać wykonanie z diagnozą przed publikacją paczki.'
            }
        }
        if ($fresh.Hash -or -not $preserved) {
            throw 'Blokada zmieniła zawartość katalogu paczek.'
        }
        if ($recovery.Hash -eq $success.Hash) {
            throw 'Sukces po zwolnieniu blokady powinien opublikować zmienioną paczkę.'
        }
    }
} finally {
    $env:TEMP = $savedTemp
    $resolvedScratch = (Resolve-Path -LiteralPath $scratch).Path
    if ($resolvedScratch -ne $scratch -or (Split-Path -Parent $resolvedScratch) -ne $artifactRoot) {
        throw "Katalog próby poza katalogiem artefaktów: $resolvedScratch"
    }
    Remove-Item -LiteralPath $resolvedScratch -Recurse -Force
}
