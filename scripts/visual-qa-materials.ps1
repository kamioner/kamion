function Get-VisualQaMaterialHashes([string]$WorldDirectory) {
    if (-not (Test-Path -LiteralPath $WorldDirectory -PathType Container)) { return }

    Get-ChildItem -LiteralPath $WorldDirectory -Recurse -File -Force -Filter '*.mat*' |
        Where-Object { $_.Name -match '\.mat(\.meta)?$' } |
        Sort-Object FullName |
        ForEach-Object {
            $stream = [IO.File]::OpenRead($_.FullName)
            try { $hash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream)) }
            finally { $stream.Dispose() }
            [pscustomobject]@{
                Path = [IO.Path]::GetRelativePath($WorldDirectory, $_.FullName).Replace('\', '/')
                SHA256 = $hash
            }
        }
}

function Assert-VisualQaMaterialHashes($Before, $After, [string]$OutputDirectory) {
    if ($Before.Count -eq 0 -and $After.Count -eq 0) { return }

    New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
    $Before | Export-Csv -LiteralPath (Join-Path $OutputDirectory 'materials-before.tsv') -Delimiter "`t"
    $After | Export-Csv -LiteralPath (Join-Path $OutputDirectory 'materials-after.tsv') -Delimiter "`t"
    $changes = @(Compare-Object -ReferenceObject $Before -DifferenceObject $After -Property Path, SHA256 -CaseSensitive)
    if ($changes.Count -gt 0) {
        $paths = ($changes.Path | Sort-Object -Unique) -join "`n  "
        throw "Visual QA changed imported world materials. See the SHA-256 manifests in $OutputDirectory.`n  $paths"
    }
    Write-Host "[VISUALQA] SHA-256 unchanged for $($Before.Count) imported world material files (.mat and .mat.meta)."
}
