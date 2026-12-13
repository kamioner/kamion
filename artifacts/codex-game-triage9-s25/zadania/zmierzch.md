# B-110 · Światło na jezdni o zmierzchu

Zadanie `codex-g9-zmierzch-s25` · M (WORKING_VALUE) · [Backlog S21](../../../docs/owner/BACKLOG-S21.md) · otwarty zakres pomiaru, próba pomocnicza PC według D73. Wynik mobilny pozostaje UNVERIFIED.

## Praca

W truck-34_dusk na Low porównaj jezdnię pod czynną latarnią i obok z wyłączoną oraz włączoną emisją. Przy potwierdzonej utracie wkładu popraw obliczenie natężenia dla stałej puli. Pomiń wymianę lamp i szwy.

## Odbiór

Zapisz różnicę luminancji w stałej ekspozycji w obu pogodach. W zasięgu lampy po zmierzchu wkład dodatni, w dzień brak dodatkowego światła. Bez nowych świateł punktowych i zmiany High.

## Wyłączny zakres zapisu

- `game/Assets/_Project/Rendering/Runtime/Sky/StreetLamps.cs`
- `game/Assets/_Project/Tests/EditMode/DuskStreetLampTests.cs`

Jeśli poprawka zależy od objawu, najpierw go odtwórz. Gdy brak reprodukcji, zachowaj dowód i nie zmieniaj zachowania gry. Przyczyny poza zakresem zgłoś liderowi. Brak danych oznacz UNVERIFIED.

## Wykonanie

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i ADR z wiersza B-110. Pracuj tylko na własnej gałęzi w osobnym worktree. Bez push, scalania, telefonów, zmian ustawień projektu, pakietów, asmdef i danych świata. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g9-zmierzch-s25`. Po pracy zwolnij go tą samą komendą z -Release zamiast -Acquire. Wszystkie procesy na pierwszym planie.

Porównaj ten sam przebieg przed i po, także visual-qa High clear i overcast. Obejrzyj PNG. Zapisz SHA, wersję danych, parametry, wyniki i dowody w `artifacts/codex-g9-zmierzch-s25/WYNIKI.md` oraz obok raportu. Po każdym kroku dopisz STATUS.md z następną komendą i zrób commit WIP.
