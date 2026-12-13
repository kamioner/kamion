# B-047 · Wjazd zestawem na Kuronia 3

Zadanie `codex-g9-wjazd-s25` · M (WORKING_VALUE) · [Backlog S21](../../../docs/owner/BACKLOG-S21.md) · otwarty etap po redo. Wymaga aktualnej migawki od lidera. Nie buduj kafli.

## Praca

Po imporcie Dojlid 4_2 i 5_2 przejedź przez otwartą bramę P11-001 i wycofaj z naczepą. Zestaw widoczny brzeg siatki z kolizją. Jeśli siatka optycznie zasłania prześwit, popraw wyłącznie pokrycie materiału.

## Odbiór

Z kabiny i lusterka widać oba końce płotu, otwór pozostaje wolny z obu stron. Zapisz najmniejszy odstęp i kontakty. Błędne położenie kolizji zgłoś z koordynatami.

## Wyłączny zakres zapisu

- `game/Assets/_Project/Rendering/Shaders/WorldFenceMesh.shader`
- `game/Assets/_Project/Tests/EditMode/FenceShaderFallbackTests.cs`

Jeśli poprawka zależy od objawu, najpierw go odtwórz. Gdy brak reprodukcji, zachowaj dowód i nie zmieniaj zachowania gry. Przyczyny poza zakresem zgłoś liderowi. Brak danych oznacz UNVERIFIED.

## Wykonanie

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i ADR z wiersza B-047. Pracuj tylko na własnej gałęzi w osobnym worktree. Bez push, scalania, telefonów, zmian ustawień projektu, pakietów, asmdef i danych świata. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g9-wjazd-s25`. Po pracy zwolnij go tą samą komendą z -Release zamiast -Acquire. Wszystkie procesy na pierwszym planie.

Porównaj ten sam przebieg przed i po, także visual-qa High clear i overcast. Obejrzyj PNG. Zapisz SHA, wersję danych, parametry, wyniki i dowody w `artifacts/codex-g9-wjazd-s25/WYNIKI.md` oraz obok raportu. Po każdym kroku dopisz STATUS.md z następną komendą i zrób commit WIP.
