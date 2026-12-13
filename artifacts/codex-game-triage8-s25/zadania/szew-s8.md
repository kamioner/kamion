# B-151 · Prowadzenie po lewej krawędzi S8

S (WORKING_VALUE) · Geometria po pomiarze · `codex-g8-szew-s8-s25` · [Backlog B-151](../../../docs/owner/BACKLOG-S21.md)

## Zakres zapisu

- `Data/Regions/s8-06/overrides.yaml`
- `tests/gis/test_b151_left_edge.py` (nowy)

## Punkt wyjścia

`Data/Regions/s8-05/overrides.yaml`. Przeczytaj także źródła z wiersza B-151.

Na way 251431118 sprawdź bezwzględne położenie lewej krawędzi po obu stronach s8-05/06 na datowanej ortofotomapie GUGiK. Zgodna szerokość nie dowodzi zgodnego położenia. Skoryguj tylko potwierdzony błąd kotwicy s8-06 w danych autorskich.

## Odbiór

Podaj odchylenia ze znakiem i niepewność georeferencji. Sprawdź zgodność poboczy i pasów z bazą B-151 oraz ciągłość linii z kabiny w obu kierunkach. Jeśli poprawka wymaga obu regionów, przekaż pomiar liderowi bez jednostronnego przesunięcia.

## Warunki pracy

Pracuj na osobnej gałęzi w swoim worktree według CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Po każdym kroku dopisz lokalny STATUS.md z następną komendą i zrób commit WIP. Bez push, scalania, zmian ustawień, pakietów, asmdef, wspólnych scen i prefabów. Nie kasuj .meta. Tylko własne lub dozwolone materiały bez marek i usług mapowych Google. Bez zapisu do Data/raw/derived i katalogów generated. Korzystaj z gotowych danych. Python generatora i pytest tylko przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd`. Zachowaj budżety GIS.

Uruchamiaj na pierwszym planie. Przed Unity lub build_world sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g8-szew-s8-s25`. Jeden proces Unity na projekt. W finally zwolnij slot tą samą komendą z -Release zamiast -Acquire. Dla zmian obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG i potwierdź wynik w Win64. Brak danych lub reprodukcji opisz jako UNVERIFIED, bez strojenia w ciemno.

Raport i dowody umieść w `artifacts/codex-g8-szew-s8-s25/` zgodnie z zasadami projektu. W WYNIKI.md podaj bazę, zmienione pliki, pomiar przed i po, wynik testu, ograniczenia i następny krok lidera.
