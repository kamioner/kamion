# B-022 · Czytelny spód wiaduktu na dojeździe

S (WORKING_VALUE) · Dane oświetlenia · `codex-g8-wiadukt-s25` · [Backlog B-022](../../../docs/owner/BACKLOG-S21.md)

## Zakres zapisu

- `Data/Regions/bialystok-industrial-c/viaduct_underdeck.json`
- `tests/gis/test_b022_underdeck.py` (nowy)

## Punkt wyjścia

`tests/gis/test_b022_signs.py` oraz `Data/Regions/bialystok-industrial-c/junctions_cameras.json`. Przeczytaj także źródła z wiersza B-022.

W 182011 i cm92458760 sprawdź przejście ze słońca pod pomost po poprawce 5e5f7b3e4. Jeśli detal nadal ginie, ustal zakres danych pod pomostem i popraw lokalne przypisanie materiału w istniejącym schemacie. Bez zmian ekspozycji sceny i identyfikacji C-12.

## Odbiór

Dla wjazdu, środka i wyjazdu pokaż te same wycinki podpory, spodu i odsłoniętej jezdni. Podaj udział czarnych pikseli i kontrast krawędzi. Detal ma być widoczny bez skoku na granicy materiału, droga poza pomostem bez zmian.

## Warunki pracy

Pracuj na osobnej gałęzi w swoim worktree według CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Po każdym kroku dopisz lokalny STATUS.md z następną komendą i zrób commit WIP. Bez push, scalania, zmian ustawień, pakietów, asmdef, wspólnych scen i prefabów. Nie kasuj .meta. Tylko własne lub dozwolone materiały bez marek i usług mapowych Google. Bez zapisu do Data/raw/derived i katalogów generated. Korzystaj z gotowych danych. Python generatora i pytest tylko przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd`. Zachowaj budżety GIS.

Uruchamiaj na pierwszym planie. Przed Unity lub build_world sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g8-wiadukt-s25`. Jeden proces Unity na projekt. W finally zwolnij slot tą samą komendą z -Release zamiast -Acquire. Dla zmian obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG i potwierdź wynik w Win64. Brak danych lub reprodukcji opisz jako UNVERIFIED, bez strojenia w ciemno.

Raport i dowody umieść w `artifacts/codex-g8-wiadukt-s25/` zgodnie z zasadami projektu. W WYNIKI.md podaj bazę, zmienione pliki, pomiar przed i po, wynik testu, ograniczenia i następny krok lidera.
