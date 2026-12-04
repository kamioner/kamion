$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$basis = Get-Content -Raw (Join-Path $root 'baza-gis.json') | ConvertFrom-Json
$part1 = @($basis.powtorzone) + @($basis.ustapily)
$part2 = @($basis.powtorzone)
$log = Get-Content (Join-Path $root 'gis.log')
$failed = @($log | ForEach-Object {
    if ($_ -match '^FAILED (\S+)') { $Matches[1] }
})
$result = @($log | Where-Object { $_ -match '^.*\b\d+ passed\b.*\bin \d+(\.\d+)?s' } | Select-Object -Last 1)
if ($result.Count -ne 1) { throw 'Brak końcowego podsumowania pytest w gis.log.' }
[pscustomobject]@{
    wynikPartii1 = $basis.wynikPartii1
    wynikPartii2 = $basis.wynikPartii2
    wynikPartii3 = $result[0]
    wspolneZPartia1 = @($failed | Where-Object { $_ -in $part1 })
    wspolneZPartia2 = @($failed | Where-Object { $_ -in $part2 })
    noweWzgledemPartii1 = @($failed | Where-Object { $_ -notin $part1 })
    noweWzgledemPartii2 = @($failed | Where-Object { $_ -notin $part2 })
    bezNiepowodzeniaWzgledemPartii1 = @($part1 | Where-Object { $_ -notin $failed })
} | ConvertTo-Json -Depth 3 | Set-Content -Encoding utf8 (Join-Path $root 'porownanie-gis.json')
