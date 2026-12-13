# B-218 · Pierwsze ruszenie z placu na klawiaturze i padzie

Zadanie `s25-g3-pierwsze-ruszenie` · S (WORKING_VALUE) · baza przeglądu `6da433c56`.
Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-218 w docs/owner/BACKLOG-S21.md wraz z przywołanymi ADR. Sprawdź stan na SHA przydzielonym przez lidera.

## Zakres

Sprawdź sześć kroków JAK-GRAC-PC §2.1 w playerze #12 według ODBIOR-12 pkt 2. Rozdziel problem instrukcji od reakcji pojazdu.

Punkt odniesienia `game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs`, `game/Assets/_Project/Input/DrivingActionCatalog.cs`.

## Odbiór

Od świeżego spawnu wykonaj oba przebiegi na domyślnych przypisaniach. Dla każdego kroku zapisz wejście, bieg, stan postojowego i reakcję zestawu. Obie próby kończą się jazdą i kontrolowanym zatrzymaniem bez dodatkowych komend. Brak pada oznacz UNVERIFIED.

## Dozwolony zapis

Wyłącznie odbiór. Przy FAIL dołącz kroki reprodukcji i wskaż miejsce poprawki. Znak + oznacza nowy plik. Pozostałe źródła tylko do odczytu.

- `+artifacts/s25-g3-pierwsze-ruszenie/WYNIKI.md`

Dowody dodatkowe trzymaj w prywatnym katalogu raportu. Po każdym kroku dopisz STATUS.md w swoim worktree z następną komendą i zrób commit WIP. Bez push, scalania, zmian wspólnych scen, prefabów, ProjectSettings, Packages, asmdef, danych generowanych i kasowania .meta. Nie używaj cudzych marek ani źródeł Google. Bez zadań w tle.

Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-g3-pierwsze-ruszenie`. W finally wykonaj tę samą komendę z -Release zamiast -Acquire. Przy zmianie obrazu wykonaj visual-qa przed i po na High clear i overcast, obejrzyj PNG. Python generatora i pytest tylko przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd`. Zachowaj cztery budżety GIS z polecenia lidera.

W raporcie po polsku podaj SHA, warunki próby, wyniki przed i po, dowody, PASS/FAIL oraz dalszy krok. Brak sprzętu, właściwego buildu lub pomiaru oznacz UNVERIFIED.
