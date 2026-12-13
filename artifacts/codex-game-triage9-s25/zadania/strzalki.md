# B-061 · Dokąd prowadzą strzałki na Kuronia

Zadanie `codex-g9-strzalki-s25` · S (WORKING_VALUE) · [Backlog S21](../../../docs/owner/BACKLOG-S21.md) · otwarty etap po redo. Wymaga aktualnej migawki od lidera. Nie buduj kafli.

## Praca

Po imporcie Dojlid 6_2 i 6_3 dodaj próbę przejazdu według ADR 0174 przez arrow_no_exit na Kuronia i dwa wewnętrzne lane_blind_end. Przypisz do punktów kadry z kabiny i rzeczywisty kierunek jazdy.

## Odbiór

Każdy z trzech przypadków ma wskazany widoczny dalszy pas lub udokumentowaną sprzeczność. Dwa sygnały graniczne rozlicz oddzielnie po załadowaniu sąsiada. Brak sceny nie daje wyniku pozytywnego.

## Wyłączny zakres zapisu

- `game/Assets/_Project/Tests/PlayMode/G9LaneContinuityTests.cs`
- `game/Assets/_Project/Tests/PlayMode/G9LaneContinuityTests.cs.meta`

Jeśli poprawka zależy od objawu, najpierw go odtwórz. Gdy brak reprodukcji, zachowaj dowód i nie zmieniaj zachowania gry. Przyczyny poza zakresem zgłoś liderowi. Brak danych oznacz UNVERIFIED.

## Wykonanie

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i ADR z wiersza B-061. Pracuj tylko na własnej gałęzi w osobnym worktree. Bez push, scalania, telefonów, zmian ustawień projektu, pakietów, asmdef i danych świata. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g9-strzalki-s25`. Po pracy zwolnij go tą samą komendą z -Release zamiast -Acquire. Wszystkie procesy na pierwszym planie.

Porównaj ten sam przebieg przed i po, także visual-qa High clear i overcast. Obejrzyj PNG. Zapisz SHA, wersję danych, parametry, wyniki i dowody w `artifacts/codex-g9-strzalki-s25/WYNIKI.md` oraz obok raportu. Po każdym kroku dopisz STATUS.md z następną komendą i zrób commit WIP.
