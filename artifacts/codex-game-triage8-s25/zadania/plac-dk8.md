# B-209 · Wjazd i cofanie z ładunkiem przy DK8

M (WORKING_VALUE) · Dane zleceń · `codex-g8-plac-dk8-s25` · [Backlog B-209](../../../docs/owner/BACKLOG-S21.md)

## Zakres zapisu

- `game/Assets/_Project/Gameplay/Resources/Nav/cargo_trips.authored.json`
- `tests/gis/test_b209_dock.py` (nowy)

## Punkt wyjścia

`Data/Plans/d67-etap5/PLAN.md` oraz `game/Assets/_Project/UI/Navigation/NavTrip.cs`. Przeczytaj także źródła z wiersza B-209.

Dla etap5-tam i etap5-powrot sprawdź bramę w1246216306, plac oraz połączenie z n12544025166. Zmierz tor zestawu Cargo24t i wprowadź wyłącznie potwierdzone korekty punktów oraz kierunków w istniejącym schemacie. Pozostaw surveyAccepted=false do odbioru placu.

## Odbiór

Oddaj dla obu kierunków szerokość dostępną, obrys przy cofaniu, minimalny odstęp i wynik planera HGV na każdym szwie. Test ma odrzucać punkt poza placem i błędny kierunek. Przy braku geometrii zapisz UNVERIFIED i nie aktywuj oferty.

## Warunki pracy

Pracuj na osobnej gałęzi w swoim worktree według CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Po każdym kroku dopisz lokalny STATUS.md z następną komendą i zrób commit WIP. Bez push, scalania, zmian ustawień, pakietów, asmdef, wspólnych scen i prefabów. Nie kasuj .meta. Tylko własne lub dozwolone materiały bez marek i usług mapowych Google. Bez zapisu do Data/raw/derived i katalogów generated. Korzystaj z gotowych danych. Python generatora i pytest tylko przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd`. Zachowaj budżety GIS.

Uruchamiaj na pierwszym planie. Przed Unity lub build_world sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g8-plac-dk8-s25`. Jeden proces Unity na projekt. W finally zwolnij slot tą samą komendą z -Release zamiast -Acquire. Dla zmian obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG i potwierdź wynik w Win64. Brak danych lub reprodukcji opisz jako UNVERIFIED, bez strojenia w ciemno.

Raport i dowody umieść w `artifacts/codex-g8-plac-dk8-s25/` zgodnie z zasadami projektu. W WYNIKI.md podaj bazę, zmienione pliki, pomiar przed i po, wynik testu, ograniczenia i następny krok lidera.
