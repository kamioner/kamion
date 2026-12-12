# B-245 · Ruszanie zestawem na pochyłym wlocie

Zadanie `s25-g3-ruszanie-na-skosie` · M (WORKING_VALUE) · baza przeglądu `6da433c56`.
Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-245 w docs/owner/BACKLOG-S21.md wraz z przywołanymi ADR. Sprawdź stan na SHA przydzielonym przez lidera.

## Zakres

Istnieją trzy scenariusze i test analityczny. Porównaj ich przebieg z PlayMode na izolowanej powierzchni testowej. Nie zmieniaj strojenia HSA.

Punkt odniesienia `tools/physics-runner/Tests/HillStartCrossSlopeTests.cs`, `tests/physics/scenarios/launch_6pct_cross_slope_zero.json`.

## Odbiór

Powtórz zero, rise_left i rise_right dla tej samej masy i komend. Zestaw przebiegi nacisków lewej i prawej strony, zwolnienie HSA, cofnięcie i odchylenie boczne. Przy odbiciu zamienia się strona dociążona, zestaw rusza pod górę. Pokaż różnice względem dotnet test tools/physics-runner/Tests i tolerancje z testu.

## Dozwolony zapis

Znak + oznacza nowy plik. Pozostałe źródła tylko do odczytu.

- `tools/physics-runner/Tests/HillStartCrossSlopeTests.cs`
- `tests/physics/scenarios/launch_6pct_cross_slope_zero.json`
- `+game/Assets/_Project/Tests/PlayMode/B245Wave3Tests.cs`
- `+game/Assets/_Project/Tests/PlayMode/B245Wave3Tests.cs.meta`
- `+artifacts/s25-g3-ruszanie-na-skosie/WYNIKI.md`

Dowody dodatkowe trzymaj w prywatnym katalogu raportu. Po każdym kroku dopisz STATUS.md w swoim worktree z następną komendą i zrób commit WIP. Bez push, scalania, zmian wspólnych scen, prefabów, ProjectSettings, Packages, asmdef, danych generowanych i kasowania .meta. Nie używaj cudzych marek ani źródeł Google. Bez zadań w tle.

Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-g3-ruszanie-na-skosie`. W finally wykonaj tę samą komendę z -Release zamiast -Acquire. Przy zmianie obrazu wykonaj visual-qa przed i po na High clear i overcast, obejrzyj PNG. Python generatora i pytest tylko przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd`. Zachowaj cztery budżety GIS z polecenia lidera.

W raporcie po polsku podaj SHA, warunki próby, wyniki przed i po, dowody, PASS/FAIL oraz dalszy krok. Brak sprzętu, właściwego buildu lub pomiaru oznacz UNVERIFIED.
