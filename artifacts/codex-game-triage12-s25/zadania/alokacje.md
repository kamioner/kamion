# B-105 · Kontrola czułości pomiaru HUD nawigacji

Rezerwa poza otwartym backlogiem. Nowa regresja dla wdrożonej pozycji. Rozmiar S (WORKING_VALUE). Źródło w docs/owner/BACKLOG-S21.md, wiersz B-105. Punkt odniesienia `game/Assets/_Project/Tests/PlayMode/NavHudTests.cs`.

## Zakres

Dodaj kontrolę dodatnią i ujemną dla rejestratora GC.Alloc używanego w nawigacji. Rozgrzej widok na sztucznej trasie, zmieniaj dystans do manewru, a w osobnym przebiegu wykonaj jawną zachowaną alokację na tym samym wątku.

## Dozwolony zapis

- `game/Assets/_Project/Tests/PlayMode/G12NavAllocControlTests.cs`
- `game/Assets/_Project/Tests/PlayMode/G12NavAllocControlTests.cs.meta`

## Odbiór

Kontrola dodatnia wykrywa alokację, puste okno jest czyste, aktualizacja HUD spełnia obecny kontrakt ZeroGc. Niedostępny recorder nie może dać zielonego wyniku. Raportuj próbki oddzielnie.

Użyj klasy G12NavAllocControlTests. Sprawdź PHONE_RUN, następnie zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g12-alokacje-s25`. Po próbie zwolnij go w finally tą samą komendą z -Release zamiast -Acquire. Dla renderów obejrzyj PNG przed i po na stanowisku testowym w High clear i overcast. Uruchom na pierwszym planie.

```powershell
pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter G12NavAllocControlTests
```

Pracuj na własnej gałęzi zgodnie z CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Bez importu świata, zmian ustawień, pakietów i asmdef. Sprawdź istniejące pokrycie przed dodaniem testu. Jeśli scenariusz już jest, wskaż test i wynik zamiast duplikować kod. Po każdym kroku STATUS.md i commit WIP. Wyniki przed i po oraz log w artifacts/codex-g12-alokacje-s25/WYNIKI.md. Nie scalaj i nie pushuj.
