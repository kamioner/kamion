# Fala 22 · DW676 z Wygody do Supraśla

Z katalogu głównego worktree sprawdź kolejkę bez zapisu.

```powershell
$w = './artifacts/regen-wave-22-s25'
foreach ($s in 'prepare','chain','reimport','final') { & "$w/$s.ps1" -WhatIf }
```

Wykonanie wymaga gałęzi wykonawczej `regen-wave-22-s25`, odbioru fal 19–21, gotowych GLB i tras Wygody oraz dk8-wasilkow-01, współdzielonego derived i lokalnych źródeł GUGiK. Polecenia wykonuj szeregowo na pierwszym planie. Pakiet używa wgpy.cmd, funkcji fal 18–19, slotu heavy i blokady Unity.

1. `& "$w/prepare.ps1" -Wave21Accepted` tworzy regionalne manifesty NMT i ORTO oraz indeksy dostępności z cache.csv. Sprawdza SHA i rozmiary rastrów oraz paczek powiatowych, importuje oba istniejące kafle i renderuje High clear/overcast przed zmianą.
2. `& "$w/chain.ps1"` wykonuje po kolei kafle 01–08. Po build_region --offline-index brak próbki wysokości zatrzymuje kolejkę przed build_world. Dalej następują generacja z kontekstem, far field, trasa, KNAV, fidelity, import Low+High i pierwszy render nowego kafla. Po poprawieniu błędu powtórz polecenie. Znaczniki ukończenia znajdują się w run/tiles.
3. Na gotowych grafach zmierz wloty i wyloty w obu kierunkach. Uzupełnij links i corridors w Data/Streaming/route_links.yaml dla ośmiu przejść planu. Sprawdź obie jezdnie Wygody, narożniki kafli 01 i 06 oraz dojazd za most na kaflu 08. Na zachodniej granicy 01 z dk8-wasilkow-01 sprawdź ciągłość geometrii i rzędnych. DW676 nie przekracza tej granicy. Porównanie bboxów etapów 1–3 nie wskazało innych wspólnych boków.
4. Zapisz poprawki jako authored_overrides, odtwórz zmienione GLB pod slotem heavy i wykonaj np. `& "$w/reimport.ps1" -Tile dw676-suprasl-01`. Bez parametru skrypt importuje wszystkie osiem nowych kafli.
5. `& "$w/final.ps1"` aktualizuje katalog i grafy, sprawdza szwy, korytarz i cztery zestawy testów GIS. Obejrzyj odpowiadające sobie PNG High clear/overcast przed i po dla obu dojazdów oraz ośmiu nowych kafli. Szczegóły ujęć zawiera Data/Plans/d67-etap4/PLAN.md. Logi, PNG i raport szwów trafiają do głównego artifacts/regen-wave-22-s25. Po odbiorze przejazdu wykonaj próbę playera przez `pwsh scripts/build-windows.ps1 -Slot -RegionsFile Data/build_regions.d67-etap4.json`.

Po każdym kroku dopisz wynik i następną komendę do STATUS.md oraz zatwierdź WIP.
