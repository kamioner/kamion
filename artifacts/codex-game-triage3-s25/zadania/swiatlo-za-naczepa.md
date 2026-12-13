# B-085 · Czerwone światło na belce i asfalcie

Zadanie `s25-g3-swiatlo-za-naczepa` · M (WORKING_VALUE) · baza przeglądu `6da433c56`.
Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-085 w docs/owner/BACKLOG-S21.md wraz z przywołanymi ADR. Sprawdź stan na SHA przydzielonym przez lidera.

## Zakres

Po próbach RGB pozostaje odbiór materiałów i kosztu. Użyj gotowego zestawu w WorldC, ADR 0182. Popraw wyłącznie potwierdzony błąd odpowiedzi belki w shaderze.

Punkt odniesienia `game/Assets/_Project/Rendering/Shaders/TruckExterior.shader`.

## Odbiór

Na Low i High nocą przy zablokowanej ekspozycji porównaj wyłączone, pozycyjne i stop na suchym oraz mokrym asfalcie. Zmierz RGB stałych pól belki, drogi i tła. Oczekuj lokalnego czerwonego odbicia bez świecenia po wyłączeniu. Dołącz p95 klatki Win64 dla tych samych ujęć.

## Dozwolony zapis

Znak + oznacza nowy plik. Pozostałe źródła tylko do odczytu.

- `game/Assets/_Project/Rendering/Shaders/TruckExterior.shader`
- `+artifacts/s25-g3-swiatlo-za-naczepa/WYNIKI.md`

Dowody dodatkowe trzymaj w prywatnym katalogu raportu. Po każdym kroku dopisz STATUS.md w swoim worktree z następną komendą i zrób commit WIP. Bez push, scalania, zmian wspólnych scen, prefabów, ProjectSettings, Packages, asmdef, danych generowanych i kasowania .meta. Nie używaj cudzych marek ani źródeł Google. Bez zadań w tle.

Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-g3-swiatlo-za-naczepa`. W finally wykonaj tę samą komendę z -Release zamiast -Acquire. Przy zmianie obrazu wykonaj visual-qa przed i po na High clear i overcast, obejrzyj PNG. Python generatora i pytest tylko przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd`. Zachowaj cztery budżety GIS z polecenia lidera.

W raporcie po polsku podaj SHA, warunki próby, wyniki przed i po, dowody, PASS/FAIL oraz dalszy krok. Brak sprzętu, właściwego buildu lub pomiaru oznacz UNVERIFIED.
