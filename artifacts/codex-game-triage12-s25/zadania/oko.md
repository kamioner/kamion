# B-069 · Pozycja oka po powrocie do kabiny

Proponowany test pozostałego zakresu. Pełny odbiór pozostaje osobny. Rozmiar S (WORKING_VALUE). Źródło w docs/owner/BACKLOG-S21.md, wiersz B-069. Punkt odniesienia `game/Assets/_Project/Tests/EditMode/DriverSeatCameraTests.cs`.

## Zakres

Utwórz rig URP w teście. Odczytaj oko względem fotela i pionowe FOV po inicjalizacji, po spojrzeniu w bok i po cyklu kabina → widok zewnętrzny → kabina z wycentrowaniem. Powtórz dla różnych proporcji ekranu.

## Dozwolony zapis

- `game/Assets/_Project/Tests/EditMode/G12SeatReturnTests.cs`
- `game/Assets/_Project/Tests/EditMode/G12SeatReturnTests.cs.meta`

## Odbiór

Po uspokojeniu rigu lokalne oko wraca do pozycji z DriverHead, pionowe FOV odpowiada D90. Raportuj odchyłki pozycji i kąta. Nie zmieniaj nastaw SAE.

Użyj klasy G12SeatReturnTests. Sprawdź PHONE_RUN, następnie zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g12-oko-s25`. Po próbie zwolnij go w finally tą samą komendą z -Release zamiast -Acquire. Dla renderów obejrzyj PNG przed i po na stanowisku testowym w High clear i overcast. Uruchom na pierwszym planie.

```powershell
pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 -Filter G12SeatReturnTests
```

Pracuj na własnej gałęzi zgodnie z CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Bez importu świata, zmian ustawień, pakietów i asmdef. Sprawdź istniejące pokrycie przed dodaniem testu. Jeśli scenariusz już jest, wskaż test i wynik zamiast duplikować kod. Po każdym kroku STATUS.md i commit WIP. Wyniki przed i po oraz log w artifacts/codex-g12-oko-s25/WYNIKI.md. Nie scalaj i nie pushuj.
