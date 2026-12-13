# Lusterka przy zwężaniu okna · B-076 · S (WORKING_VALUE)

Rezerwa fali 14. To nowy scenariusz regresji do rozważenia, bez potwierdzonego błędu. Sprawdź najpierw, czy istnieje równoważny test. Jeśli tak, wskaż go w raporcie i pomiń duplikat.

Punkt odniesienia tylko do odczytu — `game/Assets/_Project/Camera/MirrorWindowLayout.cs`. Źródło zakresu — [B-076](../pula.txt).

W Solve przesuń panel poza środek i zwiększaj SideReserve po obu stronach granicy MinHeight. Przywróć szerokość.

## Odbiór

Oba okna znikają razem poniżej minimum. Po powrocie mają początkowe prostokąty i zachowują proporcje.

Zapis wyłącznie w `game/Assets/_Project/Tests/EditMode/Regression076Tests.cs` oraz jego nowym `.meta`. STATUS.md na własnej gałęzi po każdym kroku wraz z commitem WIP. Bez zmian produkcyjnych, pobierania danych, importu świata i wspólnych scen. Ewentualny błąd zgłoś z minimalnym przykładem.

W projekcie gry we własnym worktree użyj EditMode bez scen regionów. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g14-lustra-s25`, po próbie zwolnij przez `-Release` z tym samym Pool i Owner.
```powershell
pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64
```
Zachowaj wynik i log w artifacts/codex-g14-lustra-s25/ oraz podaj nazwę nowego testu.
