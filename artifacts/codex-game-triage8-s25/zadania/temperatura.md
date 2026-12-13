# B-143 · Temperatura płynu i kontrolka w kabinie

S (WORKING_VALUE) · HUD · `codex-g8-temperatura-s25` · [Backlog B-143](../../../docs/owner/BACKLOG-S21.md)

## Zakres zapisu

- `game/Assets/_Project/UI/CabDisplays/ClusterLayout.cs`
- `game/Assets/_Project/Tests/EditMode/TurnSignalAndInstrumentTests.cs`

## Punkt wyjścia

`game/Assets/_Project/UI/CabDisplays/CabDisplaySource.cs`. Przeczytaj także źródła z wiersza B-143.

Porównaj rozruch próby od 7°C z inicjalizacją źródła na 55°C. Zachowaj oba scenariusze. ClusterLayout zaokrągla liczbę, lecz lampę i pasek liczy z surowej temperatury. Usuń możliwość wyświetlenia wartości progowej przed zapaleniem lampy, zachowując dokładność modelu i próg WarnC.

## Odbiór

Podaj WarnC minus 0,1°C, dokładny próg i wartość powyżej, potem schłodź. Zapisz tekst, kolor i stan lampy dla każdej próbki. Wartość progowa pojawia się razem z czerwonym paskiem i lampą. Powtórz próbę nominalnego nagrzewania bez fałszywego alarmu.

## Warunki pracy

Pracuj na osobnej gałęzi w swoim worktree według CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Po każdym kroku dopisz lokalny STATUS.md z następną komendą i zrób commit WIP. Bez push, scalania, zmian ustawień, pakietów, asmdef, wspólnych scen i prefabów. Nie kasuj .meta. Tylko własne lub dozwolone materiały bez marek i usług mapowych Google. Bez zapisu do Data/raw/derived i katalogów generated. Korzystaj z gotowych danych. Python generatora i pytest tylko przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd`. Zachowaj budżety GIS.

Uruchamiaj na pierwszym planie. Przed Unity lub build_world sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g8-temperatura-s25`. Jeden proces Unity na projekt. W finally zwolnij slot tą samą komendą z -Release zamiast -Acquire. Dla zmian obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG i potwierdź wynik w Win64. Brak danych lub reprodukcji opisz jako UNVERIFIED, bez strojenia w ciemno.

Raport i dowody umieść w `artifacts/codex-g8-temperatura-s25/` zgodnie z zasadami projektu. W WYNIKI.md podaj bazę, zmienione pliki, pomiar przed i po, wynik testu, ograniczenia i następny krok lidera.
