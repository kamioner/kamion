# Co 6 h: katalogi artifacts/* starsze niż 1 doba (bez lead-s25, produkty-podlasie, junctionów i działających zleceń) → F:\kamion-archiwum\artifacts + junction.
$repo='C:\Users\matma\Documents\Claude\kamion'; $dst='F:\kamion-archiwum\artifacts'; $log="$repo\artifacts\lead-s25\hdd-migrate.log"
while ($true) {
  if (Test-Path 'F:\') {
    $cut=(Get-Date).AddDays(-1); $moved=0
    foreach ($d in Get-ChildItem "$repo\artifacts" -Directory -Force) {
      if ($d.LinkType -or $d.Name -in 'lead-s25','produkty-podlasie','locks') { continue }
      if ($d.LastWriteTime -gt $cut) { continue }
      $st="$($d.FullName)\cli.status"; if ((Test-Path $st) -and ((Get-Content $st -Tail 1) -like 'started*')) { continue }
      $t=Join-Path $dst $d.Name; $a=(Get-ChildItem $d.FullName -Recurse -File -Force -EA SilentlyContinue | Measure-Object Length -Sum)
      if ($a.Sum -lt 200MB) { continue }
      robocopy $d.FullName $t /E /COPY:DAT /R:1 /W:1 /XJ /NFL /NDL /NP /NJH /NJS | Out-Null
      $b=(Get-ChildItem $t -Recurse -File -Force -EA SilentlyContinue | Measure-Object Length -Sum)
      if ($b.Count -ne $a.Count -or $b.Sum -ne $a.Sum) { continue }
      try { Remove-Item $d.FullName -Recurse -Force -EA Stop; New-Item -ItemType Junction -Path $d.FullName -Target $t | Out-Null; $moved++ } catch { robocopy $t $d.FullName /E /COPY:DAT /R:1 /W:1 /NFL /NDL /NP /NJH /NJS | Out-Null }
    }
    Add-Content $log "$(Get-Date -Format 'dd.MM HH:mm') artifacts-to-hdd: przeniesiono $moved katalogów, C wolne $([math]::Round((Get-PSDrive C).Free/1GB)) GB"
  }
  Start-Sleep 21600
}
