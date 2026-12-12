# B-064 · Powrót do pozycyjnych po hamowaniu

Rezerwa poza otwartym backlogiem. Nowa regresja dla wdrożonej pozycji. Rozmiar S (WORKING_VALUE). Źródło w docs/owner/BACKLOG-S21.md, wiersz B-064. Punkt odniesienia `game/Assets/_Project/Tests/EditMode/LampRegulationTests.cs`.

## Zakres

Na syntetycznej lampie przeprowadź sekwencję pozycyjne → stop → pozycyjne z aktywnym kierunkowskazem i bez niego. Mierz czerwony kanał liniowy po ograniczniku przed tonemappingiem, oddzielając strefy lampy.

## Dozwolony zapis

- `game/Assets/_Project/Tests/EditMode/G12BrakeReleaseTests.cs`
- `game/Assets/_Project/Tests/EditMode/G12BrakeReleaseTests.cs.meta`

## Odbiór

Sprawdź relację stop do pozycyjnych według ADR 0197 i powrót do wartości początkowej po zwolnieniu hamulca. Kontrola z identycznymi poziomami ma oblać porównanie. Dołącz próbki i maski.

Użyj klasy G12BrakeReleaseTests. Sprawdź PHONE_RUN, następnie zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g12-stop-s25`. Po próbie zwolnij go w finally tą samą komendą z -Release zamiast -Acquire. Dla renderów obejrzyj PNG przed i po na stanowisku testowym w High clear i overcast. Uruchom na pierwszym planie.

```powershell
pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 -Filter G12BrakeReleaseTests
```

Pracuj na własnej gałęzi zgodnie z CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Bez importu świata, zmian ustawień, pakietów i asmdef. Sprawdź istniejące pokrycie przed dodaniem testu. Jeśli scenariusz już jest, wskaż test i wynik zamiast duplikować kod. Po każdym kroku STATUS.md i commit WIP. Wyniki przed i po oraz log w artifacts/codex-g12-stop-s25/WYNIKI.md. Nie scalaj i nie pushuj.
