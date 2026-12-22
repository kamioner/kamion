# Do 16:18 procesy Groka i jego wyszukiwarki (rg) mają niższy priorytet, żeby nie spowalniać Codexa i Unity. Niczego nie zatrzymuje.
$end=[datetime]'2026-12-22T16:18:00'
while((Get-Date) -lt $end){
  foreach($p in Get-Process grok,rg -EA Ignore){ try{ if($p.PriorityClass -ne 'Idle'){ $p.PriorityClass='Idle' } }catch{} }
  Start-Sleep 8 }
