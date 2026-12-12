# B-149 · Płynny przejazd przez Starosielce i Jeżewo

M (WORKING_VALUE) · Optymalizacja po pomiarze · `codex-g8-plynnosc-s25` · [Backlog B-149](../../../docs/owner/BACKLOG-S21.md)

## Zakres zapisu

- `game/Assets/_Project/World/Runtime/WorldInstances.cs`
- `game/Assets/_Project/Tests/PlayMode/WorldInstancesRenderGcTests.cs`

## Punkt wyjścia

`tests/gis/test_city_budget_s25.py` oraz `game/Assets/_Project/Editor/VisualQA/SceneStats.cs`. Przeczytaj także źródła z wiersza B-149.

Oddziel koszt instancji od geometrii statycznej na route_s2242 Low i route_s0743 High. Jeśli pomiar wskaże nadmiar bliskich LOD w grupach, popraw wybór poziomu dla grup na granicy dystansu. Bez globalnego skracania zasięgu i bez zmian limitów.

## Odbiór

Porównaj w playerze tę samą trasę i sprzęt, liczbę trójkątów instancji, p95 czasu klatki i GC.Alloc. Zmiana wymaga spadku kosztu wskazanej grupy bez pogorszenia p95 i bez znikania obiektów w lusterku. Oddziel wynik budżetu całej sceny od wyniku optymalizacji.

## Warunki pracy

Pracuj na osobnej gałęzi w swoim worktree według CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Po każdym kroku dopisz lokalny STATUS.md z następną komendą i zrób commit WIP. Bez push, scalania, zmian ustawień, pakietów, asmdef, wspólnych scen i prefabów. Nie kasuj .meta. Tylko własne lub dozwolone materiały bez marek i usług mapowych Google. Bez zapisu do Data/raw/derived i katalogów generated. Korzystaj z gotowych danych. Python generatora i pytest tylko przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd`. Zachowaj budżety GIS.

Uruchamiaj na pierwszym planie. Przed Unity lub build_world sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g8-plynnosc-s25`. Jeden proces Unity na projekt. W finally zwolnij slot tą samą komendą z -Release zamiast -Acquire. Dla zmian obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG i potwierdź wynik w Win64. Brak danych lub reprodukcji opisz jako UNVERIFIED, bez strojenia w ciemno.

Raport i dowody umieść w `artifacts/codex-g8-plynnosc-s25/` zgodnie z zasadami projektu. W WYNIKI.md podaj bazę, zmienione pliki, pomiar przed i po, wynik testu, ograniczenia i następny krok lidera.
