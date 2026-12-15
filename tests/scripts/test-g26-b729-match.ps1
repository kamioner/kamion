#requires -Version 7.0
$ErrorActionPreference = 'Stop'
$root = Join-Path $PSScriptRoot '../..'
$matcher = Join-Path $root 'scripts/g26-b729-match.ps1'
$dir = Join-Path $root "artifacts/codex-g26-archiwum-s25/WORKING_VALUE-$([guid]::NewGuid())"
New-Item -ItemType Directory $dir | Out-Null
Push-Location $dir
try {
    "WORKING_VALUE $((Get-Location).Path)"
    function Get-Digest($File) {
        (Get-FileHash -LiteralPath $File -Algorithm SHA256).Hash.ToLowerInvariant()
    }
    function Assert-Case($Name, $Build, $Data, $Proof, $Code, $Matched, $Rejected, $Unknown) {
        $json = & $matcher -Metadata "$Build.json" -Manifest "$Data.sha256" -Report "$Proof.json"
        $actual = $LASTEXITCODE
        "$Name exit=$actual $json"
        $r = $json | ConvertFrom-Json
        if ($actual -ne $Code -or $r.status -ne @('MATCH','REJECTED','UNVERIFIED')[$Code] -or
            $r.matched -ne $Matched -or $r.rejected -ne $Rejected -or $r.unverified -ne $Unknown) {
            throw "Nieoczekiwany wynik próby $Name"
        }
        $counts[$Code]++
    }
    $counts = @(0,0,0)
    $ids = @{}
    foreach ($id in 'a','b') {
        Set-Content "$id.launcher" 'WORKING_VALUE launcher' -NoNewline
        Set-Content "$id.data" "WORKING_VALUE $id" -NoNewline
        Set-Content "$id.sha256" "$(Get-Digest "$id.data")  Kamion_Data/level0`n" -NoNewline
        $ids[$id] = Get-Digest "$id.sha256"
        $meta = @{exeSha256=Get-Digest "$id.launcher"; contentSha256=$ids[$id]; contentHash=$ids[$id].Substring(0,12)}
        $meta | ConvertTo-Json | Set-Content "$id.json"
        $meta.Remove('contentSha256')
        $meta | ConvertTo-Json | Set-Content "$id-short.json"
    }
    if ((Get-Digest a.launcher) -ne (Get-Digest b.launcher) -or $ids.a -eq $ids.b) { throw 'Błędna fikstura' }
    $png = [Convert]::FromBase64String('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=')
    foreach ($file in 'ok.png','bad.png','unlisted.png') {
        Set-Content $file $png -AsByteStream
    }
    $proof = @{contentSha256=$ids.a; renders=@(@{path='ok.png'; sha256=Get-Digest ok.png})}
    $proof | ConvertTo-Json -Depth 4 | Set-Content report.json
    Assert-Case zgodny a a report 0 1 0 0
    Assert-Case podmiana a b report 1 0 0 0
    Assert-Case obcyRaport b b report 1 0 0 0
    Assert-Case prefiks a-short a report 2 0 0 0
    $proof.contentSha256 = $ids.a.Substring(0,12)
    $proof | ConvertTo-Json -Depth 4 | Set-Content short.json
    Assert-Case krotkiRaport a a short 2 0 0 0
    $proof.contentSha256 = $ids.a
    $proof.renders += @{path='bad.png'; sha256=Get-Digest bad.png}
    $proof | ConvertTo-Json -Depth 4 | Set-Content mixed.json
    Add-Content bad.png 'WORKING_VALUE'
    Assert-Case uszkodzonyPNG a a mixed 1 1 1 0
    $proof.renders = @(@{path='ok.png'})
    $proof | ConvertTo-Json -Depth 4 | Set-Content incomplete.json
    Assert-Case brakSumyPNG a a incomplete 2 0 0 1
    "PASS MATCH=$($counts[0]) REJECTED=$($counts[1]) UNVERIFIED=$($counts[2])"
} finally { Pop-Location }
exit 0
