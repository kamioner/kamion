#requires -Version 7.0
<#
Metadata: build.json lub build-id.json. Manifest: kopia Kamion_Data.sha256.
Report: {"contentSha256":"…","renders":[{"path":"kadry/a.png","sha256":"…"}]}
Wyjście JSON. Kody: 0 MATCH, 1 REJECTED, 2 UNVERIFIED.
Kontrola metadanych i wymienionych PNG nie potwierdza wszystkich plików gry.
#>
param(
    [Parameter(Mandatory)][string]$Metadata,
    [Parameter(Mandatory)][string]$Manifest,
    [Parameter(Mandatory)][string]$Report
)
$ErrorActionPreference = 'Stop'

function Test-FullDigest($Value) {
    $Value -is [string] -and $Value -cmatch '\A[0-9a-fA-F]{64}\z'
}

function Read-EvidenceJson($Path) {
    $doc = Get-Content -LiteralPath $Path -Raw -Encoding utf8 | ConvertFrom-Json -AsHashtable -NoEnumerate
    if ($doc -isnot [System.Collections.IDictionary]) { throw "Oczekiwano obiektu JSON w $Path" }
    return $doc
}

$result = [ordered]@{
    status = 'UNVERIFIED'
    reason = ''
    manifestSha256 = $null
    matched = 0
    rejected = 0
    unverified = 0
    renders = @()
}
try {
    $build = Read-EvidenceJson $Metadata
    $proof = Read-EvidenceJson $Report
    $result.manifestSha256 = (Get-FileHash -LiteralPath $Manifest -Algorithm SHA256).Hash.ToLowerInvariant()
    if (!(Test-FullDigest $build.contentSha256) -or !(Test-FullDigest $proof.contentSha256)) {
        $result.reason = 'Brak pełnego contentSha256 w metadanych lub raporcie'
    } elseif ($build.contentSha256 -ne $result.manifestSha256 -or $proof.contentSha256 -ne $result.manifestSha256) {
        $result.status = 'REJECTED'
        $result.reason = 'Niezgodność SHA-256 manifestu, metadanych lub raportu'
    } elseif ($proof.renders -isnot [array] -or !$proof.renders.Count) {
        $result.reason = 'Brak listy renderów'
    } else {
        $base = (Get-Item -LiteralPath $Report).DirectoryName
        $result.renders = @(foreach ($entry in $proof.renders) {
            $row = [ordered]@{ path = $null; status = 'UNVERIFIED'; sha256 = $null }
            if ($entry -is [System.Collections.IDictionary] -and $entry.path -is [string]) {
                $row.path = $entry.path
                if ($row.path -notmatch '\.png\z' -or $row.path -match '(^[\\/]|:|(^|[\\/])\.\.([\\/]|$))') {
                    $row.status = 'REJECTED'
                } elseif (Test-FullDigest $entry.sha256) {
                    try {
                        $file = Join-Path $base $row.path
                        $row.sha256 = (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash.ToLowerInvariant()
                        $row.status = if ($row.sha256 -eq $entry.sha256) { 'MATCH' } else { 'REJECTED' }
                    } catch { $row.error = $_.Exception.Message }
                }
            }
            switch ($row.status) {
                MATCH { $result.matched++ }
                REJECTED { $result.rejected++ }
                UNVERIFIED { $result.unverified++ }
            }
            $row
        })
        if ($result.rejected) { $result.status = 'REJECTED' }
        elseif (!$result.unverified) { $result.status = 'MATCH' }
    }
} catch { $result.reason = $_.Exception.Message }

$result | ConvertTo-Json -Depth 6 -Compress
exit (@{ MATCH = 0; REJECTED = 1; UNVERIFIED = 2 }[$result.status])
