# B-024 · Czerwony pas i lico muru przy łącznicy

S (WORKING_VALUE) · Materiał po reprodukcji · `codex-g8-mur-s25` · [Backlog B-024](../../../docs/owner/BACKLOG-S21.md)

## Zakres zapisu

- `game/Assets/_Project/Environment/Shaders/WorldPBR.shader`
- `tests/gis/test_c_p1_s23_edges.py`

## Punkt wyjścia

`Data/Regions/bialystok-industrial-c/g3b_frontage_cameras.json`. Przeczytaj także źródła z wiersza B-024.

W g3b_ext34_s1482 i od strony łącznicy sprawdź płyty oraz czerwony pas w 2_4. Rozróżnij wystającą geometrię od błędnego próbkowania atlasu. Tylko dla potwierdzonego przecieku UV skoryguj próbkowanie tej roli, bez zmian całego atlasu.

## Odbiór

Porównaj granicę pasa i poziome spoiny na pochyłości w ruchu. Bez domieszki sąsiedniej tekstury, zielonej czapy i samotnego panelu. Porównaj drugi mur jako kontrolę. Błąd siatki przekaż z pozycją i kadrem.

## Warunki pracy

Pracuj na osobnej gałęzi w swoim worktree według CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Po każdym kroku dopisz lokalny STATUS.md z następną komendą i zrób commit WIP. Bez push, scalania, zmian ustawień, pakietów, asmdef, wspólnych scen i prefabów. Nie kasuj .meta. Tylko własne lub dozwolone materiały bez marek i usług mapowych Google. Bez zapisu do Data/raw/derived i katalogów generated. Korzystaj z gotowych danych. Python generatora i pytest tylko przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd`. Zachowaj budżety GIS.

Uruchamiaj na pierwszym planie. Przed Unity lub build_world sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g8-mur-s25`. Jeden proces Unity na projekt. W finally zwolnij slot tą samą komendą z -Release zamiast -Acquire. Dla zmian obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG i potwierdź wynik w Win64. Brak danych lub reprodukcji opisz jako UNVERIFIED, bez strojenia w ciemno.

Raport i dowody umieść w `artifacts/codex-g8-mur-s25/` zgodnie z zasadami projektu. W WYNIKI.md podaj bazę, zmienione pliki, pomiar przed i po, wynik testu, ograniczenia i następny krok lidera.
