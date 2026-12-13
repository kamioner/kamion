# B-241 · Właściwe ograniczenie po każdej stronie drogi

Zadanie `s25-g3-znaki-kierunkowe` · M (WORKING_VALUE) · baza przeglądu `6da433c56`.
Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-241 w docs/owner/BACKLOG-S21.md wraz z przywołanymi ADR. Sprawdź stan na SHA przydzielonym przez lidera.

## Zakres

speed_signs odczytuje sec.maxspeed dla obu kierunków. Przenieś kierunek źródłowej drogi do EdgeSection i dobieraj wartość w miejscu tarczy. Porównaj z tools/worldgen/navgraph/build_route_graph.py i ADR 0150.

Punkt odniesienia `tools/worldgen/streetscape/furniture.py`, `tools/worldgen/roads/network.py`.

## Odbiór

pytest na dwukierunkowej drodze z różnymi limitami, odwróconej geometrii i łańcuchu kilku dróg. Sprawdź kod B-33, stronę i normalną względem kierunku GPS. Brak tagu kierunkowego zachowuje dotychczasowe reguły, authored_override nie tworzy tarczy. Bez eksportu kafli.

## Dozwolony zapis

Znak + oznacza nowy plik. Pozostałe źródła tylko do odczytu.

- `tools/worldgen/streetscape/furniture.py`
- `tools/worldgen/roads/network.py`
- `+tests/gis/test_b241_sign_direction.py`
- `+artifacts/s25-g3-znaki-kierunkowe/WYNIKI.md`

Dowody dodatkowe trzymaj w prywatnym katalogu raportu. Po każdym kroku dopisz STATUS.md w swoim worktree z następną komendą i zrób commit WIP. Bez push, scalania, zmian wspólnych scen, prefabów, ProjectSettings, Packages, asmdef, danych generowanych i kasowania .meta. Nie używaj cudzych marek ani źródeł Google. Bez zadań w tle.

Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-g3-znaki-kierunkowe`. W finally wykonaj tę samą komendę z -Release zamiast -Acquire. Przy zmianie obrazu wykonaj visual-qa przed i po na High clear i overcast, obejrzyj PNG. Python generatora i pytest tylko przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd`. Zachowaj cztery budżety GIS z polecenia lidera.

W raporcie po polsku podaj SHA, warunki próby, wyniki przed i po, dowody, PASS/FAIL oraz dalszy krok. Brak sprzętu, właściwego buildu lub pomiaru oznacz UNVERIFIED.
