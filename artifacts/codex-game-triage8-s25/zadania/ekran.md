# B-021 · Widoczność przez ekran akustyczny na 182011

M (WORKING_VALUE) · Materiał po reprodukcji · `codex-g8-ekran-s25` · [Backlog B-021](../../../docs/owner/BACKLOG-S21.md)

## Zakres zapisu

- `game/Assets/_Project/World/Import/WorldPbrMaterials.cs`
- `tests/gis/test_putry_b021.py`

## Punkt wyjścia

`tools/worldgen/streetscape/materials.py`. Przeczytaj także źródła z wiersza B-021.

Sprawdź po imporcie EAST_WALL i LINK_WALL z testu w 1_3 i 2_3. Jeśli przeszklenie stało się czarną ścianą, prześledź przypisanie materiału i skoryguj tylko obsługę tej roli. Nie zmieniaj krycia pozostałych ekranów.

## Odbiór

W obu pogodach za górą widać obiekt kontrolny, cokół go zasłania. Sprawdź przejazd pod kątem sortowania szyb i porównaj nieprzezroczysty ekran kontrolny. Osobno potwierdź strzałki i linię stopu na ortofoto.

## Warunki pracy

Pracuj na osobnej gałęzi w swoim worktree według CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Po każdym kroku dopisz lokalny STATUS.md z następną komendą i zrób commit WIP. Bez push, scalania, zmian ustawień, pakietów, asmdef, wspólnych scen i prefabów. Nie kasuj .meta. Tylko własne lub dozwolone materiały bez marek i usług mapowych Google. Bez zapisu do Data/raw/derived i katalogów generated. Korzystaj z gotowych danych. Python generatora i pytest tylko przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd`. Zachowaj budżety GIS.

Uruchamiaj na pierwszym planie. Przed Unity lub build_world sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g8-ekran-s25`. Jeden proces Unity na projekt. W finally zwolnij slot tą samą komendą z -Release zamiast -Acquire. Dla zmian obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG i potwierdź wynik w Win64. Brak danych lub reprodukcji opisz jako UNVERIFIED, bez strojenia w ciemno.

Raport i dowody umieść w `artifacts/codex-g8-ekran-s25/` zgodnie z zasadami projektu. W WYNIKI.md podaj bazę, zmienione pliki, pomiar przed i po, wynik testu, ograniczenia i następny krok lidera.
