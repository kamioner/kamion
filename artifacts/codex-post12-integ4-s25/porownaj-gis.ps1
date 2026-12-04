$ErrorActionPreference = 'Stop'
$basis = Get-Content -Raw (Join-Path $PSScriptRoot 'baza-gis.json') | ConvertFrom-Json
$log = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'gis.log')
$failed = @($log | ForEach-Object {
    if ($_ -match '^FAILED (\S+)') { $Matches[1] }
})
$summary = $log | Where-Object { $_ -match '\b\d+ passed\b.*\bin \d+(\.\d+)?s' } | Select-Object -Last 1
if (!$summary) { throw 'Brak końcowego podsumowania pytest w gis.log.' }

[pscustomobject]@{
    wynikPartii3 = $basis.wynikPartii3
    wynikPartii4 = $summary
    wspolneZPartia3 = @($failed | Where-Object { $_ -in $basis.wspolneZPartia2 })
    noweWzgledemPartii3 = @($failed | Where-Object { $_ -notin $basis.wspolneZPartia2 })
    bezNiepowodzeniaWzgledemPartii3 = @($basis.wspolneZPartia2 | Where-Object { $_ -notin $failed })
} | ConvertTo-Json -Depth 3 | Set-Content -Encoding utf8 -LiteralPath (Join-Path $PSScriptRoot 'porownanie-gis.json')
