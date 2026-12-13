# B-083 · Zacieki i osad na tylnych drzwiach

Zadanie `s25-g3-tyl-naczepy` · S (WORKING_VALUE) · baza przeglądu `6da433c56`.
Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-083 w docs/owner/BACKLOG-S21.md wraz z przywołanymi ADR. Sprawdź stan na SHA przydzielonym przez lidera.

## Zakres

Zmiana osadu jest już w kodzie. Odbierz efekt w DrivingLab na gotowym zestawie. ADR służy wyłącznie jako odniesienie. Zachowaj obecną barwę.

Punkt odniesienia `docs/adr/0182-dusk-civil-twilight-end-rear-soiling.md`.

## Odbiór

Porównaj tył na wprost i pod kątem w dzień oraz o zmierzchu z referencją B-083. Oceń próg, belkę, rygle i klosze na zbliżeniu i w całym kadrze. Osad pozostaje widoczny, zacieki nie tworzą regularnego grzebienia, lampy zachowują czytelność. Oznacz miejsca wad na kopii PNG.

## Dozwolony zapis

Wyłącznie odbiór. Przy FAIL dołącz kroki reprodukcji i wskaż miejsce poprawki. Znak + oznacza nowy plik. Pozostałe źródła tylko do odczytu.

- `+artifacts/s25-g3-tyl-naczepy/WYNIKI.md`

Dowody dodatkowe trzymaj w prywatnym katalogu raportu. Po każdym kroku dopisz STATUS.md w swoim worktree z następną komendą i zrób commit WIP. Bez push, scalania, zmian wspólnych scen, prefabów, ProjectSettings, Packages, asmdef, danych generowanych i kasowania .meta. Nie używaj cudzych marek ani źródeł Google. Bez zadań w tle.

Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-g3-tyl-naczepy`. W finally wykonaj tę samą komendę z -Release zamiast -Acquire. Przy zmianie obrazu wykonaj visual-qa przed i po na High clear i overcast, obejrzyj PNG. Python generatora i pytest tylko przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd`. Zachowaj cztery budżety GIS z polecenia lidera.

W raporcie po polsku podaj SHA, warunki próby, wyniki przed i po, dowody, PASS/FAIL oraz dalszy krok. Brak sprzętu, właściwego buildu lub pomiaru oznacz UNVERIFIED.
