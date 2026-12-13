# B-058 · Łańcuch przy chodniku bez migotania

S (WORKING_VALUE) · LOD po reprodukcji · `codex-g8-lancuch-s25` · [Backlog B-058](../../../docs/owner/BACKLOG-S21.md)

## Zakres zapisu

- `game/Assets/_Project/World/Runtime/WorldPropTierPolicy.cs`
- `tests/gis/test_chain_bollards_0183.py`

## Punkt wyjścia

`tools/worldgen/streetscape/chain_bollards.py`. Przeczytaj także źródła z wiersza B-058.

Na gotowej bibliotece z rdzeniem sprawdź przejazd obok U-12b w Dojlidach 3_2 na PC Low. Ustal faktyczny identyfikator prototypu oraz moment zmiany LOD. Jeśli polityka zasięgu odcina rdzeń, zawęź poprawkę do tego prototypu.

## Odbiór

Pokaż sekwencję klatek przed zmianą LOD, w jej trakcie i po niej, jadąc w obie strony. Zlicz zaniki dolnego łańcucha na tle jasnej kostki. Wyklucz naprzemienne znikanie i powrót oraz zmianę zasięgu innych słupków.

## Warunki pracy

Pracuj na osobnej gałęzi w swoim worktree według CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Po każdym kroku dopisz lokalny STATUS.md z następną komendą i zrób commit WIP. Bez push, scalania, zmian ustawień, pakietów, asmdef, wspólnych scen i prefabów. Nie kasuj .meta. Tylko własne lub dozwolone materiały bez marek i usług mapowych Google. Bez zapisu do Data/raw/derived i katalogów generated. Korzystaj z gotowych danych. Python generatora i pytest tylko przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd`. Zachowaj budżety GIS.

Uruchamiaj na pierwszym planie. Przed Unity lub build_world sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g8-lancuch-s25`. Jeden proces Unity na projekt. W finally zwolnij slot tą samą komendą z -Release zamiast -Acquire. Dla zmian obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG i potwierdź wynik w Win64. Brak danych lub reprodukcji opisz jako UNVERIFIED, bez strojenia w ciemno.

Raport i dowody umieść w `artifacts/codex-g8-lancuch-s25/` zgodnie z zasadami projektu. W WYNIKI.md podaj bazę, zmienione pliki, pomiar przed i po, wynik testu, ograniczenia i następny krok lidera.
