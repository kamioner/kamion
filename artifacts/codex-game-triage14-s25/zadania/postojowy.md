# Ostrzeżenie po zmianie pojazdu · B-219 · M (WORKING_VALUE)

Rezerwa fali 14. To nowy scenariusz regresji do rozważenia, bez potwierdzonego błędu. Sprawdź najpierw, czy istnieje równoważny test. Jeśli tak, wskaż go w raporcie i pomiń duplikat.

Punkt odniesienia tylko do odczytu — `game/Assets/_Project/UI/Driving/ParkingBrakeWarningTracker.cs`. Źródło zakresu — [B-219](../pula.txt).

Odtwórz Poll po aktywnym alarmie, spadku licznika przy respawnie i ponownym ruszeniu.

## Odbiór

Synchronizacja nie gra sygnału. Kolejny przyrost gra raz. Sprawdź Alpha po FadeSeconds i kolejnym odpytywaniu.

Zapis wyłącznie w `game/Assets/_Project/Tests/EditMode/Regression219Tests.cs` oraz jego nowym `.meta`. STATUS.md na własnej gałęzi po każdym kroku wraz z commitem WIP. Bez zmian produkcyjnych, pobierania danych, importu świata i wspólnych scen. Ewentualny błąd zgłoś z minimalnym przykładem.

W projekcie gry we własnym worktree użyj EditMode bez scen regionów. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g14-postojowy-s25`, po próbie zwolnij przez `-Release` z tym samym Pool i Owner.
```powershell
pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64
```
Zachowaj wynik i log w artifacts/codex-g14-postojowy-s25/ oraz podaj nazwę nowego testu.
