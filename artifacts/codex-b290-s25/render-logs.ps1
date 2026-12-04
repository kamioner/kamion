$ErrorActionPreference = 'Stop'
foreach ($phase in 'before','after') {
    $lines = @("B-290 | Blender Offline | $(if ($phase -eq 'before') { 'PRZED' } else { 'PO' })")
    foreach ($part in 'exterior','trailer') {
        $asset = if ($part -eq 'exterior') { 'TRAKT' } else { 'NACZEPA' }
        foreach ($case in 'clean','extra','omitted') {
            $label = switch ($case) {
                clean { 'poprawny eksport' }
                extra { 'FBX z siatką COL_B290_EXTRA (1 trójkąt)' }
                omitted { 'ten sam FBX, siatka usunięta z manifestu' }
            }
            $log = Get-Content -LiteralPath (Join-Path $PSScriptRoot "$part-$phase-$case.log")
            $check = $log -match 'EXPORT CHECK:'
            $exitLine = $log -match '^exit='
            if ($check.Count -ne 1 -or $exitLine.Count -ne 1) {
                throw "Brak wyniku w $part-$phase-$case"
            }
            $lines += '', "$asset | $label"
            $lines += $log -match '^CHECK LOD0: \d+ tris|^ERROR LOD0:'
            $lines += "$check ($exitLine)"
        }
    }
    $caption = 'label:' + ($lines -join "`n")
    $image = Join-Path $PSScriptRoot "walidacja-$phase.png"
    magick -background '#101b26' -fill '#e6edf4' -font Consolas -pointsize 17 $caption -bordercolor '#101b26' -border 18x14 $image
    if ($LASTEXITCODE -ne 0) { throw "Nie powstała plansza $phase" }
}
