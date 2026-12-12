# B-103 · Nazwy i numery słupków na trasie C

M (WORKING_VALUE) · Dane UI · `codex-g8-przystanki-s25` · [Backlog B-103](../../../docs/owner/BACKLOG-S21.md)

## Zakres zapisu

- `Data/Regions/bialystok-industrial-c/bus_stops.authored.json` (nowy)
- `tests/gis/test_b103_stops.py` (nowy)

## Punkt wyjścia

`docs/owner/RESEARCH-PACK-02.md` oraz `Data/Regions/bialystok-industrial-c/roads.graph.json`. Przeczytaj także źródła z wiersza B-103.

Odtwórz listę przystanków z lokalnego OSM i porównaj z licencjonowanym GTFS. Dla każdej strony ulicy zapisz nazwę, numer słupka, identyfikatory źródeł, datę, dystans i kierunek. To dane wejściowe dla UI, bez nowych ikon GPS.

## Odbiór

Rozlicz różnicę liczebności wobec 52 węzłów z B-103. Przyjmuj wyłącznie zgodną nazwę i ulicę w promieniu do 30 m według RESEARCH-PACK-02. Testuj parę naprzeciwko siebie i remis. Brak licencji lub niejednoznaczność oznacza UNVERIFIED bez publikacji danych GTFS.

## Warunki pracy

Pracuj na osobnej gałęzi w swoim worktree według CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Po każdym kroku dopisz lokalny STATUS.md z następną komendą i zrób commit WIP. Bez push, scalania, zmian ustawień, pakietów, asmdef, wspólnych scen i prefabów. Nie kasuj .meta. Tylko własne lub dozwolone materiały bez marek i usług mapowych Google. Bez zapisu do Data/raw/derived i katalogów generated. Korzystaj z gotowych danych. Python generatora i pytest tylko przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd`. Zachowaj budżety GIS.

Uruchamiaj na pierwszym planie. Przed Unity lub build_world sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g8-przystanki-s25`. Jeden proces Unity na projekt. W finally zwolnij slot tą samą komendą z -Release zamiast -Acquire. Dla zmian obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG i potwierdź wynik w Win64. Brak danych lub reprodukcji opisz jako UNVERIFIED, bez strojenia w ciemno.

Raport i dowody umieść w `artifacts/codex-g8-przystanki-s25/` zgodnie z zasadami projektu. W WYNIKI.md podaj bazę, zmienione pliki, pomiar przed i po, wynik testu, ograniczenia i następny krok lidera.
