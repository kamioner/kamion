# B-018 · Świerk z bliska w bocznej szybie

M (WORKING_VALUE) · Shader roślinności · `codex-g8-swierk-s25` · [Backlog B-018](../../../docs/owner/BACKLOG-S21.md)

## Zakres zapisu

- `game/Assets/_Project/Rendering/Shaders/Vegetation.shader`
- `game/Assets/_Project/Tests/EditMode/VegetationCrownLodTests.cs`

## Punkt wyjścia

`tests/gis/test_horizon_0170.py`. Przeczytaj także źródła z wiersza B-018.

Na aktualnym modelu z e5ea3a244 odtwórz obrót kamery przy świerku do 3 m. Oddziel brak gałęzi w modelu od szwu oświetlenia krzyżujących się kart. Przy potwierdzeniu błędu normalnych popraw tylko ścieżkę iglaków bez zmiany modelu.

## Odbiór

Porównaj obie strony korony w ruchu i cień przy ziemi, także po odsunięciu poza 4 m. Oś kart nie daje stałego jasnego pasa ani nagłego odwrócenia cienia. Sprawdź kontrolnie drzewo liściaste i koszt GPU.

## Warunki pracy

Pracuj na osobnej gałęzi w swoim worktree według CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Po każdym kroku dopisz lokalny STATUS.md z następną komendą i zrób commit WIP. Bez push, scalania, zmian ustawień, pakietów, asmdef, wspólnych scen i prefabów. Nie kasuj .meta. Tylko własne lub dozwolone materiały bez marek i usług mapowych Google. Bez zapisu do Data/raw/derived i katalogów generated. Korzystaj z gotowych danych. Python generatora i pytest tylko przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd`. Zachowaj budżety GIS.

Uruchamiaj na pierwszym planie. Przed Unity lub build_world sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g8-swierk-s25`. Jeden proces Unity na projekt. W finally zwolnij slot tą samą komendą z -Release zamiast -Acquire. Dla zmian obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG i potwierdź wynik w Win64. Brak danych lub reprodukcji opisz jako UNVERIFIED, bez strojenia w ciemno.

Raport i dowody umieść w `artifacts/codex-g8-swierk-s25/` zgodnie z zasadami projektu. W WYNIKI.md podaj bazę, zmienione pliki, pomiar przed i po, wynik testu, ograniczenia i następny krok lidera.
