# B-220 · Pierwsza jazda z pełnej mapy na S8

S (WORKING_VALUE) · Próba i poprawka GPS · `codex-g8-start-s8-s25` · [Backlog B-220](../../../docs/owner/BACKLOG-S21.md)

## Zakres zapisu

- `game/Assets/_Project/Gameplay/Resources/Nav/nav_trips.json`
- `game/Assets/_Project/Tests/PlayMode/NavTripTests.cs`

## Punkt wyjścia

`docs/owner/ODBIOR-12.md` oraz `game/Assets/_Project/UI/Navigation/NavigationService.cs`. Przeczytaj także źródła z wiersza B-220.

Na kopii paczki lidera sprawdź build-id.json i zakres scen według sekcji B-220. Przy zerze ofert przejedź zwykły cel s8 z C. Dodaj regresję ciągłości celu na szwach, skoryguj jedynie potwierdzone błędy sekwencji s8. Nie zmieniaj katalogu przewozów.

## Odbiór

Po skanie sprawdź cykl Tykocin → Mońki → S8 → Wasilków → brak. Po wyborze S8 zapisz cel na mapie, prowadzenie C → Maczka i dojazd do s8-05 wraz z gitSha i contentHash. Zmiana katalogu wymaga ponownego przeliczenia macierzy. Końcowy odbiór paczki należy do lidera.

## Warunki pracy

Pracuj na osobnej gałęzi w swoim worktree według CLAUDE.md, docs/owner/AGENT-RULES.md i docs/06*. Po każdym kroku dopisz lokalny STATUS.md z następną komendą i zrób commit WIP. Bez push, scalania, zmian ustawień, pakietów, asmdef, wspólnych scen i prefabów. Nie kasuj .meta. Tylko własne lub dozwolone materiały bez marek i usług mapowych Google. Bez zapisu do Data/raw/derived i katalogów generated. Korzystaj z gotowych danych. Python generatora i pytest tylko przez `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd`. Zachowaj budżety GIS.

Uruchamiaj na pierwszym planie. Przed Unity lub build_world sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g8-start-s8-s25`. Jeden proces Unity na projekt. W finally zwolnij slot tą samą komendą z -Release zamiast -Acquire. Dla zmian obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG i potwierdź wynik w Win64. Brak danych lub reprodukcji opisz jako UNVERIFIED, bez strojenia w ciemno.

Raport i dowody umieść w `artifacts/codex-g8-start-s8-s25/` zgodnie z zasadami projektu. W WYNIKI.md podaj bazę, zmienione pliki, pomiar przed i po, wynik testu, ograniczenia i następny krok lidera.
