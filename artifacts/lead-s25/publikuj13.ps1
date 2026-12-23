# Podmiana sprawdzonych kafli z E:\codex-publikacja13-s25. Najpierw sumy, potem kopia, potem kontrola; błąd = przywrócenie.
param([string[]]$Tiles, [switch]$Go)
$Tiles = @($Tiles -split ',' | Where-Object { $_ })
$r='C:\Users\matma\Documents\Claude\kamion'; $p='E:\codex-publikacja13-s25'
$new=Get-Content $p\new.json -Raw | ConvertFrom-Json -AsHashtable; $old=Get-Content $p\old.json -Raw | ConvertFrom-Json -AsHashtable
function Get-Sha($f){ (Get-FileHash -LiteralPath $f -Algorithm SHA256).Hash.ToLower() }
$bad=0
foreach($t in $Tiles){
  if(-not $new.ContainsKey($t)){ "BRAK $t w new.json"; exit 2 }
  $todo=@(); $gone=@($old[$t].Keys | Where-Object { -not $new[$t].ContainsKey($_) }).Count; $err=@()
  foreach($k in $old[$t].Keys){ $f="$r\$k"; if(-not(Test-Path -LiteralPath $f)){ $err+="brak starego $k" } elseif((Get-Sha $f) -ne $old[$t][$k]){ $err+="stary zmieniony $k" } }
  foreach($k in $new[$t].Keys){ if($old[$t][$k] -eq $new[$t][$k]){continue}
    if(-not $old[$t].ContainsKey($k) -and (Test-Path -LiteralPath "$r\$k")){ $err+="plik spoza spisu $k" }
    if((Get-Sha "$p\trial\$k") -ne $new[$t][$k]){ $err+="próba niezgodna $k" }; $todo+=$k }
  "$t do podmiany $($todo.Count), stare spoza nowego spisu (zostają) $gone, błędy $($err.Count)"
  if($err.Count){ $err | Select-Object -First 5; $bad++; continue }
  if(-not $Go){ continue }
  $done=@()
  try {
    foreach($k in $todo){ $f="$r\$k"; New-Item -ItemType Directory -Force (Split-Path $f) | Out-Null
      Copy-Item -LiteralPath "$p\trial\$k" "$f.pub13" -Force -ErrorAction Stop; $done+=$k; Move-Item -LiteralPath "$f.pub13" $f -Force -ErrorAction Stop }
    foreach($k in $new[$t].Keys){ if((Get-Sha "$r\$k") -ne $new[$t][$k]){ throw "SHA po podmianie: $k" } }
    "  OPUBLIKOWANY $t, SHA $($new[$t].Count)/$($new[$t].Count)"
  } catch { "  BŁĄD $_ → przywracam"; $bad++
    foreach($k in $done){ if($old[$t].ContainsKey($k)){ Copy-Item -LiteralPath "$p\backup\$k" "$r\$k" -Force } else { Remove-Item -LiteralPath "$r\$k" -Force -ErrorAction SilentlyContinue }; Remove-Item -LiteralPath "$r\$k.pub13" -Force -ErrorAction SilentlyContinue } }
}
"koniec, kafle z błędem: $bad"; exit $bad
