# B-104 · Ostrzeżenie przed punktem bez powrotu

Zadanie `s25-g3-ostrzezenie-kabina` · S (WORKING_VALUE) · baza przeglądu `6da433c56`.
Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-104 w docs/owner/BACKLOG-S21.md wraz z przywołanymi ADR. Sprawdź stan na SHA przydzielonym przez lidera.

## Zakres

Logika ostrzegania w jeździe swobodnej działa offline. Sprawdź z kabiny moment i czytelność ostrzeżenia bez celu GPS. Nie zmieniaj reguł zakazów godzinowych.

Punkt odniesienia `game/Assets/_Project/Core/Navigation/NoReturnWarning.cs`.

## Odbiór

Przejedź dwukrotnie przez oznaczony wjazd, zawróć pomiędzy próbami i wykonaj kontrolę bez flagi. Każdy wjazd daje jedno czytelne ostrzeżenie przed granicą, kontrola pozostaje cicha. Zapisz odległość i czas do granicy oraz film z HUD.

## Dozwolony zapis

Wyłącznie odbiór. Przy FAIL dołącz kroki reprodukcji i wskaż miejsce poprawki. Znak + oznacza nowy plik. Pozostałe źródła tylko do odczytu.

- `+artifacts/s25-g3-ostrzezenie-kabina/WYNIKI.md`

Dowody dodatkowe trzymaj w prywatnym katalogu raportu. Po każdym kroku dopisz STATUS.md w swoim worktree z następną komendą i zrób commit WIP. Bez push, scalania, zmian wspólnych scen, prefabów, ProjectSettings, Packages, asmdef, danych generowanych i kasowania .meta. Nie używaj cudzych marek ani źródeł Google. Bez zadań w tle.

Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-g3-ostrzezenie-kabina`. W finally wykonaj tę samą komendę z -Release zamiast -Acquire. Przy zmianie obrazu wykonaj visual-qa przed i po na High clear i overcast, obejrzyj PNG. Python generatora i pytest tylko przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd`. Zachowaj cztery budżety GIS z polecenia lidera.

W raporcie po polsku podaj SHA, warunki próby, wyniki przed i po, dowody, PASS/FAIL oraz dalszy krok. Brak sprzętu, właściwego buildu lub pomiaru oznacz UNVERIFIED.
