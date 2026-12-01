# Fala 21 · DK65 z Moniek do Grajewa

Uruchamiaj polecenia z katalogu głównego worktree. Podgląd działa również na gałęzi przygotowawczej.

```powershell
$w = './artifacts/regen-wave-21-s25'
foreach ($step in 'prepare','chain','reimport','final') { & "$w/$step.ps1" -WhatIf }
```

1. Po odbiorze fali 20 przygotuj osobny worktree na gałęzi `regen-wave-21-s25`. Zapewnij gotowe GLB i trasę Moniek, junction derived oraz dostęp do lokalnego cache. Przed generacją potwierdź rozszerzenie okna OSM i pokrycie PRG pierścieni ±4200 m według Data/Plans/d67-etap3/PLAN.md. Sprawdź zasięg powiatów 2008 i 2004. Potwierdź maski NoData ortofoto i zgodność wysokości na granicy Moniek.
2. Wykonaj `& "$w/prepare.ps1" -Wave20Accepted`. Skrypt odtwarza regionalne manifesty z cache.csv, weryfikuje SHA-256 i rozmiary rastrów oraz archiwów powiatowych, importuje Mońki i renderuje High clear/overcast przed pracami.
3. Uruchom `& "$w/chain.ps1"` na pierwszym planie. Kolejka zaczyna od pilota 01–09, następnie prowadzi do 23. Każdy build_region korzysta z --offline-index. Brak próbek NMT zatrzymuje przebieg przed build_world. Po pierwszym imporcie powstają kadry bazowe. Po usunięciu przyczyny błędu ponów komendę. Znaczniki ukończonych kafli są w run/tiles.
4. Zmierz wloty i wyloty obu pasów dla 23 par z szwy.csv. Pierwsza para prowadzi z monki do dk65-grajewo-01 na way 98072434. Pozostałe 22 łączą kolejne kafle. Etapy 1 i 2 mają dojazd pośredni przez dotychczasową sieć. Zachowaj ich linki i korytarze. Po pomiarze uzupełnij Data/Streaming/route_links.yaml i przejedź trasę w obu kierunkach. Sprawdź skręt na DW670, przejazdy kolejowe, przeprawy przez Biebrzę, Kanał Rudzki i w Rudzie oraz wlot DW665.
5. Poprawki zapisuj w authored_overrides. Po regeneracji poprawionego GLB pod slotem heavy wykonaj np. `& "$w/reimport.ps1" -Tile dk65-grajewo-08`. Bez -Tile skrypt importuje wszystkie 23 kafle.
6. Uruchom `& "$w/final.ps1"`. Odbierz katalog, graf, korytarz i raport szwów oraz testy budżetowe. Porównaj PNG tych samych kamer przed i po, w obu pogodach. Logi, raport szwów i kadry są w głównym artifacts/regen-wave-21-s25. Po odbiorze wykonaj `pwsh scripts/build-windows.ps1 -Slot -RegionsFile Data/build_regions.d67-etap3.json`.

Po każdym kroku dopisz wynik i następną komendę do STATUS.md i zatwierdź WIP.
