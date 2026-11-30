# Wyniki codex-reimport-disk-s25

Gałąź `codex-reimport-disk-s25`, baza `ef09e64eb`. Zmiana dotyczy reimportu fali 18 przed buildem #11.

## Przyczyna i liczby

Polecenie `robocopy /XD "$generated/World"` z mieszaną pisownią separatorów nie wykluczało katalogu na tym Windows. Fixture potwierdził skopiowanie obcego kafla. Poprawka kopiuje wspólne Assets z pominięciem katalogu `World` i dodaje istniejące Unity Assets tylko dla kafli danej kolejki. Zachowuje `World.meta` i pozostałe metadane. [Dowód PowerShell](fixture.txt)

| Pomiar lub plan | Wynik |
| --- | ---: |
| Incydent 30.11 według HANDOVER 07:30 | ~62 GB na robotnika, ~310 GB dla 5, 0,7 GB wolnego |
| Źródłowe `Data/raw/derived/*/world`, 54 katalogi | 41 411 303 950 B (38,57 GiB), 10 694 pliki |
| Obiekty LFS pod `artifacts/` w pełnym checkoutcie | 1 874 802 482 B (1,75 GiB), 981 plików |
| `-WhatIf` na tym worktree z 308,7 GiB wolnego | 5 kolejek, maks. 38 GiB na robotnika, 230 GiB wraz z 40 GiB rezerwy |
| `-WhatIf -Lanes 1/2/3/4/5`, z rezerwą | 169 / 184 / 211 / 220 / 230 GiB |

Surowe GLB i znaki były już podłączane przez junctiony. Początkowy `Library` nie był kopiowany. Poprawka ogranicza LFS przez sparse checkout obejmujący kod i dane importera oraz podłącza dodatkowo `Data/photos` i `art-source/world/megascans`, których importer używa do odczytu. Cache CC0, nakładki tekstur i propsów oraz wyjścia Unity są prywatne. Dokładny podział historycznych 62 GB i rzeczywisty szczyt po poprawce pozostają `UNVERIFIED`. Model rezerwuje 12 GiB na część wspólną i dla każdego kafla większą z wartości 3 × rozmiar GLB/plików world i 2 × rozmiar istniejących wyników Unity, plus tekstury i propsy. Współczynniki to `WORKING_VALUE`. [Auto](whatif-0.txt) · [1](whatif-1.txt) · [2](whatif-2.txt) · [3](whatif-3.txt) · [4](whatif-4.txt) · [5](whatif-5.txt)

## Zmiany i weryfikacja

- `artifacts/regen-wave-18-s25/reimport-all.ps1` i `reimport-worktrees.ps1` obsługują 1–5 kolejek, ponowne bramki miejsca i sprzątanie po potwierdzonej publikacji. `-KeepWorkers` zachowuje checkouty. `reimport-worker.ps1` sprawdza rezerwę przed importem kafla. Podział i wersja sparse wchodzą do identyfikatora checkoutu. Walidacja wejścia, biblioteki, scen i publikacji nadal używa SHA-256 i pełnej listy ścieżek.
- `artifacts/regen-wave-18-s25/test-reimport-worktrees.ps1` dał 17 PASS. Sprawdził m.in. granice budżetu, brak kopii obcego kafla, zmianę GLB za junctionem, naprawę podmienionego wyniku i zachowanie źródeł po sprzątaniu. `README.md` fali opisuje uruchomienie i wznowienie. `STATUS.md` zawiera kroki i wyniki. [Fixture](fixture.txt)
- Cztery zadane pliki GIS dały 61 PASS / 1 FAIL. `test_hero_bridge.py::test_asset_matches_spec` wykrył rozbieżność hasha specyfikacji wiaduktu Bieżeństwa. Binarny odczyt obiektów Git potwierdził oba te same hashe w bazie przed poprawką. [Pytest](pytest-gis.txt) · [Porównanie z bazą](gis-baseline.txt)
- Zgodnie z zakresem wykonano fixture i `-WhatIf`. Unity, reimport, build #11 i nowe rendery High clear/overcast pozostają do wykonania przez lidera. Treść świata i chronione ścieżki nie były modyfikowane.

## Następny krok dla lidera

Po integracji uruchom z worktree fali. Pierwsze polecenie wyliczy budżet z jego aktualnych Assets i wolnego miejsca. Drugie uruchomi reimport na pierwszym planie.

```powershell
pwsh -NoProfile -File artifacts/regen-wave-18-s25/reimport-all.ps1 -WhatIf
pwsh -NoProfile -File artifacts/regen-wave-18-s25/reimport-all.ps1
```

Jeśli zatrzymasz reimport, zachowaj checkouty i wznów z tą samą liczbą kolejek przez `-Lanes <liczba>`. Po `reimport.complete` uruchom preflight i build #11 wg README fali.
