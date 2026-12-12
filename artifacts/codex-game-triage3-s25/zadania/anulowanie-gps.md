# B-222 · Czy usunięty cel wraca po restarcie

Zadanie `s25-g3-anulowanie-gps` · S (WORKING_VALUE) · baza przeglądu `6da433c56`.
Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-222 w docs/owner/BACKLOG-S21.md wraz z przywołanymi ADR. Sprawdź stan na SHA przydzielonym przez lidera.

## Zakres

ClearRoute usuwa lokalny klucz po zapisie końca trasy. Zweryfikuj trwałość z JAK-GRAC-PC §5.1 na izolowanym profilu. Nie zmieniaj plików B-221.

Punkt odniesienia `game/Assets/_Project/UI/Navigation/NavigationService.cs`, `game/Assets/_Project/Gameplay/NavStreamFollower.cs`.

## Odbiór

Win64 dla celu lokalnego i zwykłego korytarza. Porównaj zwykłe zamknięcie i przerwanie własnej instancji testowej po potwierdzonym anulowaniu. Po restarcie zanotuj cel i prowadzenie. Powrót celu oznacza FAIL. Dodaj kontrolę z zachowanym celem.

## Dozwolony zapis

Wyłącznie odbiór. Przy FAIL dołącz kroki reprodukcji i wskaż miejsce poprawki. Znak + oznacza nowy plik. Pozostałe źródła tylko do odczytu.

- `+artifacts/s25-g3-anulowanie-gps/WYNIKI.md`

Dowody dodatkowe trzymaj w prywatnym katalogu raportu. Po każdym kroku dopisz STATUS.md w swoim worktree z następną komendą i zrób commit WIP. Bez push, scalania, zmian wspólnych scen, prefabów, ProjectSettings, Packages, asmdef, danych generowanych i kasowania .meta. Nie używaj cudzych marek ani źródeł Google. Bez zadań w tle.

Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-g3-anulowanie-gps`. W finally wykonaj tę samą komendę z -Release zamiast -Acquire. Przy zmianie obrazu wykonaj visual-qa przed i po na High clear i overcast, obejrzyj PNG. Python generatora i pytest tylko przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd`. Zachowaj cztery budżety GIS z polecenia lidera.

W raporcie po polsku podaj SHA, warunki próby, wyniki przed i po, dowody, PASS/FAIL oraz dalszy krok. Brak sprzętu, właściwego buildu lub pomiaru oznacz UNVERIFIED.
