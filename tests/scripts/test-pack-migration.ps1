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
    $hasManifest = Test-Path -LiteralPath $manifestPath
    $manifest = if ($hasManifest) { Get-Content -LiteralPath $manifestPath }
    $manifestHash = if ($hasManifest) { (Get-FileHash -LiteralPath $manifestPath -Algorithm SHA256).Hash }
    $outFiles = if (Test-Path -LiteralPath $out) { Get-ChildItem -LiteralPath $out -Force }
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

    $console = $output -join "`n"
    $diagnostic = [regex]::Match($console, "(?s)Robocopy \(kod (\d+)\), paczka 'A-dane-male', źródło\b.*?fixture-memory")
    $result = [pscustomobject]@{
        Code = $code
        Entries = $entries
        Hash = $hash
        ManifestHash = $manifestHash
        ShaRows = @($manifest | Where-Object { $_ -match '^kamion-A-dane-male\.zip\s+.*[0-9A-F]{64}$' }).Count
        HashMatches = [bool]($hash -and ($manifest -match "$hash$"))
        Ready = [bool]($manifest -match '^GOTOWE ')
        ConsoleReady = $console -match '(?m)^GOTOWE '
        Ok = $console -match '(?m)^OK .*kamion-A-dane-male\.zip'
        MissingOptional = [bool]($manifest -match '^  BRAK: .*raw[\\/]fab\|')
        RefsDiagnostic = $console -match "(?s)wymaganego katalogu.*paczka 'A-dane-male'.*raw[\\/]refs"
        Diagnostic = $diagnostic.Success -and [int]$diagnostic.Groups[1].Value -ge 8
        Skipped = -not ($outFiles | Where-Object Name -Match '^kamion-[BC]-.*\.zip$')
        TempClean = -not ((Get-ChildItem -LiteralPath $env:TEMP) -or
            ($outFiles | Where-Object Name -NotIn 'MANIFEST.txt', 'kamion-A-dane-male.zip', 'NOWY-PC-KAMION.md'))
    }
    Write-Host ("{0} exit={1} pliki={2} wpis_SHA256={3} zgodny_SHA256={4} GOTOWE_manifest={5} GOTOWE_konsola={6} OK={7} diagnoza_Robocopy={8} diagnoza_refs={9} B_C_pominiete={10} czysto={11}" -f
        $label, $result.Code, $entries.Count, $result.ShaRows, $result.HashMatches, $result.Ready, $result.ConsoleReady,
        $result.Ok, $result.Diagnostic, $result.RefsDiagnostic, $result.Skipped, $result.TempClean)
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

    foreach ($source in 'fab', 'mapillary', 'osm', 'cc0') {
        New-Item -ItemType Directory -Path "$scratch/Data/raw/$source" | Out-Null
        Set-Content -LiteralPath "$scratch/Data/raw/$source/fixture.txt" -Value 'Dane syntetyczne.'
    }
    $complete = Measure-Archive "$scratch/b521-existing" 'refs_komplet'
    Copy-Item -LiteralPath "$scratch/b521-existing" -Destination "$scratch/b521-file-existing" -Recurse
    Rename-Item -LiteralPath "$scratch/Data/raw/refs" -NewName 'refs-odlaczone'
    $missing = Measure-Archive "$scratch/b521-missing" 'refs_brak'
    $missingRetry = Measure-Archive "$scratch/b521-existing" 'refs_brak_ponowienie'
    Set-Content -LiteralPath "$scratch/Data/raw/refs" -Value 'Zwykły plik zamiast katalogu.'
    $file = Measure-Archive "$scratch/b521-file" 'refs_plik'
    $fileRetry = Measure-Archive "$scratch/b521-file-existing" 'refs_plik_ponowienie'
    $missingZipPreserved = $complete.Hash -eq $missingRetry.Hash
    $missingManifestPreserved = $complete.ManifestHash -eq $missingRetry.ManifestHash
    $fileZipPreserved = $complete.Hash -eq $fileRetry.Hash
    $fileManifestPreserved = $complete.ManifestHash -eq $fileRetry.ManifestHash
    Write-Host "refs_brak: ZIP_zachowany=$missingZipPreserved manifest_zachowany=$missingManifestPreserved"
    Write-Host "refs_plik: ZIP_zachowany=$fileZipPreserved manifest_zachowany=$fileManifestPreserved"

    if (-not $Observe) {
        foreach ($result in $success, $native, $recovery) {
            if ($result.Code -ne 0 -or $result.Entries.Count -ne 2 -or
                'Data/raw/refs/czytelny.txt' -notin $result.Entries -or
                '_pamiec-claude/memory/blokada.txt' -notin $result.Entries -or
                $result.ShaRows -ne 1 -or -not ($result.HashMatches -and $result.Ready -and $result.Ok -and
                    $result.Skipped -and $result.TempClean -and $result.MissingOptional)) {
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
        if ($complete.Code -ne 0 -or $complete.Entries.Count -ne 6 -or
            'Data/raw/refs/czytelny.txt' -notin $complete.Entries -or $complete.ShaRows -ne 1 -or
            -not ($complete.HashMatches -and $complete.Ready -and $complete.ConsoleReady -and
                  $complete.Ok -and $complete.Skipped -and $complete.TempClean)) {
            throw 'Kompletna paczka A powinna zawierać sześć plików i zgodny SHA-256.'
        }
        foreach ($result in $missing, $missingRetry, $file, $fileRetry) {
            if ($result.Code -eq 0 -or $result.ConsoleReady -or $result.Ok -or
                -not ($result.RefsDiagnostic -and $result.Skipped -and $result.TempClean)) {
                throw 'Brak katalogu refs lub plik w jego miejscu powinien przerwać wykonanie przed publikacją.'
            }
        }
        if ($missing.Hash -or $missing.ShaRows -or $missing.Ready -or $file.Hash -or $file.ShaRows -or $file.Ready -or
            -not ($missingZipPreserved -and $missingManifestPreserved -and $fileZipPreserved -and $fileManifestPreserved)) {
            throw 'Błędne źródło refs zmieniło paczkę lub jej manifest.'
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
