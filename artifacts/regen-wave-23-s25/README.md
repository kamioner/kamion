# Fala 23 · DK8 od Katrynki do Korycina

Po odbiorze fali 22 i scaleniu danych codex-gugik-etap5-s25 uruchom pakiet z osobnego worktree na gałęzi `regen-wave-23-s25`. Zapewnij junction derived, gotowy GLB i trasę kotwicy dk8-korycin-01. Wszystkie polecenia wykonuj kolejno na pierwszym planie.

```powershell
$w = './artifacts/regen-wave-23-s25'
& "$w/prepare.ps1" -Wave22Accepted -WhatIf
& "$w/chain.ps1" -Pilot -WhatIf
& "$w/chain.ps1" -WhatIf
& "$w/reimport.ps1" -Tile dk8-korycin-02 -WhatIf
& "$w/final.ps1" -WhatIf
```

1. Wykonaj prepare bez `-WhatIf`. Przygotowanie indeksów offline i Assert-Inputs wymagają zgodnego cache.csv, manifestów, rozmiarów i SHA-256 dla arkuszy oraz paczek powiatowych. Sprawdź maski NoData ortofoto. Skrypt zapisuje kadry kotwicy High clear/overcast.
2. Uruchom chain z `-Pilot` bez `-WhatIf`. Dla 02 i 03 build_region stosuje indeks offline i kontrolowany IDW na marginesie. Braki NMT, niespójna trasa lub brak schematu turn_restrictions przerywają pracę przed build_world. Obejrzyj PNG z pierwszego importu, zmierz szwy i sprawdź przejazd zestawu w obu kierunkach, zwłaszcza ukośny wyjazd z 01 (way 808947563).
3. Po odbiorze pilota wykonaj pełne chain. Znaczniki run/tiles pozwalają wznowić od pierwszego nieukończonego kafla. Sprawdź przeprawy przez Brzozówkę, koło Popiołówki i nad Kumiałką, wloty DW671 i ograniczenia z hgv.csv. Zmierz wloty i wyloty obu pasów na 17 szwach z planu. Wprowadź pomierzone połączenia do Data/Streaming/route_links.yaml. Łącznik DW671 do Jasionówki wymaga osobnego etapu.
4. Zapisz poprawki w authored_overrides. Po regeneracji poprawionego GLB pod slotem heavy uruchom reimport z nazwą kafla. Bez -Tile skrypt obejmuje wszystkie 17.
5. Wykonaj final. Odbierz katalog, graf z zakazami skrętu, ciągłość korytarzy fal 19–23, raport szwów i cztery testy GIS. Porównaj PNG tych samych kamer High clear i overcast przed/po w głównym artifacts/regen-wave-23-s25/vqa. Po odbiorze uruchom `pwsh scripts/build-windows.ps1 -Slot -RegionsFile Data/build_regions.d67-etap5.json` i zmierz budżet w playerze.
