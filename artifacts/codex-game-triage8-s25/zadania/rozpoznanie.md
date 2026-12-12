# B-032 · Rozpoznanie ronda i pierwszeństwa w trasie

S (WORKING_VALUE) · Odbiór integracyjny · `codex-g8-rozpoznanie-s25` · [Backlog B-032](../../../docs/owner/BACKLOG-S21.md)

## Zakres zapisu

- `Data/Regions/bialystok-industrial-c/sbs_recognition.json`

## Punkt wyjścia

`Data/Regions/bialystok-industrial-c/sbs_cameras.json` oraz `Data/Regions/bialystok-industrial-c/sbs_references.json`. Przeczytaj także źródła z wiersza B-032.

Po integracji porównaj tablicę ronda 149248 i zwrot D-1 na 4312632 z datowanymi referencjami. Sprawdź też podporę 1259231 i barierę 962702. Zachowaj istniejące pozy i identyfikatory. Zaktualizuj ocenę wyłącznie na podstawie obejrzanych par.

## Odbiór

Dla każdego ujęcia zapisz rewizję i parę PNG, dla ronda stosunek szerokości tablicy do kadru, dla D-1 widoczną stronę. Oddziel błąd pozy od błędu obiektu. Nie nadpisuj historycznej oceny D51 przy braku porównywalnego zdjęcia.

## Warunki pracy

Pracuj na osobnej gałęzi w swoim worktree według CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Po każdym kroku dopisz lokalny STATUS.md z następną komendą i zrób commit WIP. Bez push, scalania, zmian ustawień, pakietów, asmdef, wspólnych scen i prefabów. Nie kasuj .meta. Tylko własne lub dozwolone materiały bez marek i usług mapowych Google. Bez zapisu do Data/raw/derived i katalogów generated. Korzystaj z gotowych danych. Python generatora i pytest tylko przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd`. Zachowaj budżety GIS.

Uruchamiaj na pierwszym planie. Przed Unity lub build_world sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g8-rozpoznanie-s25`. Jeden proces Unity na projekt. W finally zwolnij slot tą samą komendą z -Release zamiast -Acquire. Dla zmian obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG i potwierdź wynik w Win64. Brak danych lub reprodukcji opisz jako UNVERIFIED, bez strojenia w ciemno.

Raport i dowody umieść w `artifacts/codex-g8-rozpoznanie-s25/` zgodnie z zasadami projektu. W WYNIKI.md podaj bazę, zmienione pliki, pomiar przed i po, wynik testu, ograniczenia i następny krok lidera.
