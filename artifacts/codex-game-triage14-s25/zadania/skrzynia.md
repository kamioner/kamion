# Neutralne nazwy danych skrzyni · B-065 · S (WORKING_VALUE)

Rezerwa fali 14. To nowy scenariusz regresji do rozważenia, bez potwierdzonego błędu. Sprawdź najpierw, czy istnieje równoważny test. Jeśli tak, wskaż go w raporcie i pomiń duplikat.

Punkt odniesienia tylko do odczytu — `game/Assets/_Project/Vehicle/Physics/Definitions/Data/amt12_od_class.gearbox.json`. Źródło zakresu — [B-065](../pula.txt).

Dodaj kontrolę nazw plików i publicznych identyfikatorów definicji pojazdu. Użyj wycofanego identyfikatora z B-065 wyłącznie w tymczasowej próbce negatywnej.

## Odbiór

Wykryj także zmianę wielkości liter. Zwróć ścieżkę naruszenia, zaakceptuj bieżącą neutralną definicję.

Zapis wyłącznie w `game/Assets/_Project/Tests/EditMode/Regression065Tests.cs` oraz jego nowym `.meta`. STATUS.md na własnej gałęzi po każdym kroku wraz z commitem WIP. Bez zmian produkcyjnych, pobierania danych, importu świata i wspólnych scen. Ewentualny błąd zgłoś z minimalnym przykładem.

W projekcie gry we własnym worktree użyj EditMode bez scen regionów. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g14-skrzynia-s25`, po próbie zwolnij przez `-Release` z tym samym Pool i Owner.
```powershell
pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64
```
Zachowaj wynik i log w artifacts/codex-g14-skrzynia-s25/ oraz podaj nazwę nowego testu.
