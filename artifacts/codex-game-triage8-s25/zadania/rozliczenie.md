# B-161 · Jedna wypłata za przyjęty kurs

M (WORKING_VALUE) · Logika zapisu · `codex-g8-rozliczenie-s25` · [Backlog B-161](../../../docs/owner/BACKLOG-S21.md)

## Zakres zapisu

- `game/Assets/_Project/Gameplay/DeliveryLedger.cs` (nowy)
- `game/Assets/_Project/Gameplay/DeliveryLedger.cs.meta` (nowy)
- `game/Assets/_Project/Tests/PlayMode/DeliveryLedgerTests.cs` (nowy)
- `game/Assets/_Project/Tests/PlayMode/DeliveryLedgerTests.cs.meta` (nowy)

## Punkt wyjścia

`docs/owner/B-161-ODBIOR-DOSTAWY.md` oraz `game/Assets/_Project/Core/Navigation/RouteTracker.cs`. Przeczytaj także źródła z wiersza B-161.

Wdróż trwały zapis kursu i salda jako jedną transakcję. Przyjmij potwierdzenie rozładunku i wartość W z zewnątrz. Rozróżnij przyjęcie D od definicji T. Samo Arrived nie rozlicza. Nie ustalaj stawek, waluty ani zasad manewru. Integracja z prawdziwą rampą pozostaje poza kartą.

## Odbiór

Wykonaj osiem prób z dokumentu na prywatnym profilu. Otwórz zapis w świeżym procesie po przerwaniu przed i po zatwierdzeniu. Po ponowieniu dla D saldo wynosi S + W, a wpis wypłaty jest jeden. Drugi kurs o tym samym T ma własne D.

## Warunki pracy

Pracuj na osobnej gałęzi w swoim worktree według CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Po każdym kroku dopisz lokalny STATUS.md z następną komendą i zrób commit WIP. Bez push, scalania, zmian ustawień, pakietów, asmdef, wspólnych scen i prefabów. Nie kasuj .meta. Tylko własne lub dozwolone materiały bez marek i usług mapowych Google. Bez zapisu do Data/raw/derived i katalogów generated. Korzystaj z gotowych danych. Python generatora i pytest tylko przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd`. Zachowaj budżety GIS.

Uruchamiaj na pierwszym planie. Przed Unity lub build_world sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g8-rozliczenie-s25`. Jeden proces Unity na projekt. W finally zwolnij slot tą samą komendą z -Release zamiast -Acquire. Dla zmian obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG i potwierdź wynik w Win64. Brak danych lub reprodukcji opisz jako UNVERIFIED, bez strojenia w ciemno.

Raport i dowody umieść w `artifacts/codex-g8-rozliczenie-s25/` zgodnie z zasadami projektu. W WYNIKI.md podaj bazę, zmienione pliki, pomiar przed i po, wynik testu, ograniczenia i następny krok lidera.
