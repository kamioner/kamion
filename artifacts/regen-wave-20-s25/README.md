# Fala 20 · DW678 od Krywlan do Łupianki Starej

Podgląd z katalogu głównego worktree przygotowawczego lub wykonawczego:

```powershell
$w = './artifacts/regen-wave-20-s25'
foreach ($s in 'prepare','chain','reimport','final') {
    & "$w/$s.ps1" -WhatIf
}
```

**Warunki startu.** Lider odbiera falę 19, integruje jej trasy i katalog oraz dane z `codex-gugik-etap2-s25`. W osobnym worktree na gałęzi `regen-wave-20-s25` zapewnia dostęp do gotowych GLB i tras Krywlan i Wiaduktu, źródeł GUGiK i współdzielonego derived. Sprawdzić roczniki, NoData, zgodność wysokości po obu stronach granic oraz paczki powiatu 2013 dla tła. Tabele arkuszy i paczek w Data/Plans/d67-etap2 muszą odzwierciedlać rzeczywisty cache. Pakiet korzysta ze śledzonych funkcji fal 18 i 19 w bieżącym checkoutcie oraz z wgpy.cmd.

1. Po odbiorze uruchomić `& "$w/prepare.ps1" -Wave19Accepted`. Przełącznik jest potwierdzeniem lidera. Skrypt sprawdza statusy GUGiK, importuje dwa kafle dojazdowe i zapisuje bazowe PNG High clear/overcast. Obejrzeć kadry przy obu granicach Wiaduktu.
2. Uruchomić `& "$w/chain.ps1"`. Po odbiorze należy dostarczyć Data/Plans/d67-etap2/cache.csv z kolumnami manifest,godlo,local_path,sha256 według formatu etapu 1. Skrypt sprawdza wszystkie regionalne manifesty i wykonuje build_region --offline-index dla każdego z 13 nowych kafli, następnie build_world z otoczeniem, far_field, eksport trasy, KNAV, fidelity i import Low+High. Pierwszy udany import daje kadry bazowe nowego kafla. Polecenia wykonywać po kolei na pierwszym planie. Slot heavy i blokadę Unity obsługują funkcje pakietu. Po błędzie poprawić przyczynę i powtórzyć chain. Znaczniki ukończonych kafli są w run/tiles.
3. Na gotowych grafach zmierzyć kierunkowe wloty i wyloty dla 14 wierszy szwy.csv. Uzupełnić links i corridors w Data/Streaming/route_links.yaml. Zachować trasę DW669 na Wiadukcie. Dla DW678 sprawdzić przejazd od wschodniej do południowej krawędzi i powrót, właściwe jezdnie i łącznice. Odebrać przejazd zestawem w obu kierunkach aż do mety wewnątrz dw678-13. Współrzędne planu pochodzą z osi nieskierowanej.
4. Poprawki geometrii zapisać jako authored_overrides, odtworzyć odpowiednie GLB pod slotem heavy i wywołać np. `& "$w/reimport.ps1" -Tile dw678-01`. Bez -Tile skrypt ponawia import 13 kafli.
5. Uruchomić `& "$w/final.ps1"`. Sprawdzić eksport katalogu, linki, graf, raport szwów i cztery testy GIS. Porównać before/after dla tych samych kamer w obu pogodach, na dojazdach i obiektach inżynierskich. Raport szwów, logi i PNG trafiają do głównego artifacts/regen-wave-20-s25. Po odbiorze wszystkich 14 przejść wykonać próbny player przez `pwsh scripts/build-windows.ps1 -Slot -RegionsFile Data/build_regions.d67-etap2.json`.

Po każdym kroku dopisać wynik i następną komendę do STATUS.md oraz zatwierdzić WIP na gałęzi wykonawczej.
