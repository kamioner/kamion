# Fala 24 · DW670 Goniądz–Suchowola

W katalogu głównym worktree sprawdź kolejkę bez uruchamiania generatorów.

```powershell
$w = './artifacts/regen-wave-24-s25'
foreach ($step in 'prepare','chain','reimport','final') { & "$w/$step.ps1" -WhatIf }
```

1. Po odbiorze fali 23 i integracji danych z `codex-gugik-etap6-s25` użyj osobnego worktree wykonawczego na gałęzi `regen-wave-24-s25`. Zapewnij junction derived, gotowe GLB i trasy dla Moniek i siedmiu kafli DK65. Według `Data/Plans/d67-etap6/PLAN.md` sprawdź pokrycie OSM z marginesem, PRG i paczki powiatów 2011 oraz 2001 w otoczeniu. Odbierz NMPT, maski NoData ortofoto i roczniki na szwach.
2. Uruchom `& "$w/prepare.ps1" -Wave23Accepted`. Wymagany cache.csv ma kolumny manifest, godlo, local_path, sha256. Skrypt tworzy regionalne indeksy offline, sprawdza pliki względem SHA i rozmiarów oraz statusy arkuszy i paczek. Importuje osiem kafli dojazdu i zapisuje High clear/overcast przed pracami.
3. Uruchom na pierwszym planie `& "$w/chain.ps1"`. Skrypt buduje kolejno dw670-01…21. Po build_region --offline-index sprawdza brakujące próbki, archiwizuje terrain.json (w tym obszary napraw IDW), uruchamia --check-route i sprawdza turn_restrictions.json przed build_world. Przejrzyj naprawy przy jezdni i szwach. Po imporcie każdego nowego kafla powstają pierwsze kadry bazowe. Po usunięciu przyczyny przerwania ponów chain. Znaczniki są w run/tiles.
4. Dla każdej wizyty z przejazd.csv zmierz wlot, punkt pośredni i wylot obu pasów. Uzupełnij Data/Streaming/route_links.yaml o linki i pełne korytarze w obu kierunkach. DK65 06 → 07 → 06 i DW670 20 → 21 → 20 mają osobne przejścia przez tę samą granicę. Sprawdź dojazd do DW670, przejazd kolejowy i włączenie w DK8. Zapisuj poprawki w authored_overrides. Po regeneracji poprawionego GLB pod slotem heavy ponów import np. `& "$w/reimport.ps1" -Tile dw670-20`.
5. Uruchom `& "$w/final.ps1"`. Sprawdź katalog, KRTG, graf, korytarze, raport szwów i budżety. Obejrzyj odpowiadające sobie PNG High clear/overcast przed i po dla dojazdu, podejścia do Goniądza i włączenia w DK8. Logi, terrain.json, szwy i PNG znajdziesz w głównym artifacts/regen-wave-24-s25. Po odbiorze wykonaj `pwsh scripts/build-windows.ps1 -Slot -RegionsFile Data/build_regions.d67-etap6.json`.

Po każdym kroku dopisz wynik i następną komendę do STATUS.md oraz zatwierdź WIP.
