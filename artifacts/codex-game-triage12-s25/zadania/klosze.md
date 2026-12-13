# B-063 · Migotanie klosza podczas oddalania

Proponowany test pozostałego zakresu. Pełny odbiór pozostaje osobny. Rozmiar M (WORKING_VALUE). Źródło w docs/owner/BACKLOG-S21.md, wiersz B-063. Punkt odniesienia `game/Assets/_Project/Tests/EditMode/TruckLampLensTests.cs`.

## Zakres

Wyrenderuj w pamięci lampę z materiałem gry na poruszającej się względem kamery próbce. Przejdź w obu kierunkach przez zakres wygaszania detalu z LensFade. Zbieraj jasność obszaru klosza i dostępność pomiaru GPU.

## Dozwolony zapis

- `game/Assets/_Project/Tests/EditMode/G12LensTravelTests.cs`
- `game/Assets/_Project/Tests/EditMode/G12LensTravelTests.cs.meta`

## Odbiór

Pokaż przebiegi jasności i największy skok dla High i Low. Dla tej samej pozycji po powrocie obraz odpowiada referencji w granicach zmierzonego szumu powtórzeń. Brak licznika GPU oznacz UNVERIFIED. Bez deklaracji kosztu playera.

Użyj klasy G12LensTravelTests. Sprawdź PHONE_RUN, następnie zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g12-klosze-s25`. Po próbie zwolnij go w finally tą samą komendą z -Release zamiast -Acquire. Dla renderów obejrzyj PNG przed i po na stanowisku testowym w High clear i overcast. Uruchom na pierwszym planie.

```powershell
pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 -Filter G12LensTravelTests
```

Pracuj na własnej gałęzi zgodnie z CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Bez importu świata, zmian ustawień, pakietów i asmdef. Sprawdź istniejące pokrycie przed dodaniem testu. Jeśli scenariusz już jest, wskaż test i wynik zamiast duplikować kod. Po każdym kroku STATUS.md i commit WIP. Wyniki przed i po oraz log w artifacts/codex-g12-klosze-s25/WYNIKI.md. Nie scalaj i nie pushuj.
