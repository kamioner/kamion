# B-062 · Przesłony luster IV–VI

Proponowany test pozostałego zakresu. Pełny odbiór pozostaje osobny. Rozmiar M (WORKING_VALUE). Źródło w docs/owner/BACKLOG-S21.md, wiersz B-062. Punkt odniesienia `game/Assets/_Project/Tests/EditMode/MirrorFieldOfVisionTests.cs`.

## Zakres

Zbuduj w pamięci stanowisko z Tractor4x2_Graybox, kamerą odbicia i znacznikami w istniejących polach widzenia. Dla każdej klasy porównaj maskę znaczników w RenderTexture z kabiną i bez jej przesłon. Pomiń warstwę samej tafli.

## Dozwolony zapis

- `game/Assets/_Project/Tests/EditMode/G12MirrorOcclusionTests.cs`
- `game/Assets/_Project/Tests/EditMode/G12MirrorOcclusionTests.cs.meta`

## Odbiór

Zapisz widoczne i zasłonięte piksele osobno dla każdej klasy. Kontrola bez przesłony widzi cel, pełna przesłona usuwa go z obrazu. Brak kamery lub pusty obraz kontrolny przerywa próbę. Dołącz maski.

Użyj klasy G12MirrorOcclusionTests. Sprawdź PHONE_RUN, następnie zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g12-lustra-s25`. Po próbie zwolnij go w finally tą samą komendą z -Release zamiast -Acquire. Dla renderów obejrzyj PNG przed i po na stanowisku testowym w High clear i overcast. Uruchom na pierwszym planie.

```powershell
pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 -Filter G12MirrorOcclusionTests
```

Pracuj na własnej gałęzi zgodnie z CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Bez importu świata, zmian ustawień, pakietów i asmdef. Sprawdź istniejące pokrycie przed dodaniem testu. Jeśli scenariusz już jest, wskaż test i wynik zamiast duplikować kod. Po każdym kroku STATUS.md i commit WIP. Wyniki przed i po oraz log w artifacts/codex-g12-lustra-s25/WYNIKI.md. Nie scalaj i nie pushuj.
