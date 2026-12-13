$ErrorActionPreference='Stop'
function Read-Envelope($file) {
    $document = [System.Text.Json.JsonDocument]::Parse([string](Get-Content "$PSScriptRoot/$file.json" -Raw))
    $fields = @{}
    foreach ($item in $document.RootElement.EnumerateObject()) {
        $fields.Add($item.Name, $item.Value.GetRawText())
    }
    $document.Dispose()
    return $fields
}
foreach ($stage in 'before','after') {
    $source = Read-Envelope "$stage-0"
    $legacy = Read-Envelope "$stage-legacy"
    if ($legacy.schema -ne '1' -or $legacy.overrides -cne $source.overrides) {throw 'legacy'}
    foreach ($i in 1,2) {
        $saved = Read-Envelope "$stage-$i"
        $changed = @($source.Keys | Where-Object { $source[$_] -cne $saved[$_] } | Sort-Object)
        "$stage/$i keys=$($saved.Count) schema=$($saved.schema) changed-or-missing=$($changed -join ',') scale=$($saved.keySteerScale)"
        if ($stage -eq 'after' -and ($saved.Count -ne $source.Count -or ($changed -join ',') -ne 'keySteerScale' -or [double]$saved.keySteerScale -ne (1+$i/4))) {throw 'roundtrip'}
    }
}
