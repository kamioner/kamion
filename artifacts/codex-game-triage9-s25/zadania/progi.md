# B-057 · Przejazd przez progi hal

Zadanie `codex-g9-progi-s25` · M (WORKING_VALUE) · [Backlog S21](../../../docs/owner/BACKLOG-S21.md) · otwarty etap po redo. Wymaga aktualnej migawki od lidera. Nie buduj kafli.

## Praca

Dla obu bram P11-094 po imporcie Dojlid sprawdź, czy pas jest dojazdem. Dla dojazdów dodaj próbę wolnego najazdu prosto i ukośnie. Rejestruj profil pod kołami, styki podwozia i miejsce utraty kontaktu.

## Odbiór

Dla każdej bramy podaj funkcję pasa, zmierzony spadek i wynik przejazdu lub przyczynę wyłączenia. Próba wykrywa kontrolnie dodany uskok. Nie zmieniaj zawieszenia, by ukryć błąd drogi.

## Wyłączny zakres zapisu

- `game/Assets/_Project/Tests/PlayMode/G9GateApproachTests.cs`
- `game/Assets/_Project/Tests/PlayMode/G9GateApproachTests.cs.meta`

Jeśli poprawka zależy od objawu, najpierw go odtwórz. Gdy brak reprodukcji, zachowaj dowód i nie zmieniaj zachowania gry. Przyczyny poza zakresem zgłoś liderowi. Brak danych oznacz UNVERIFIED.

## Wykonanie

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i ADR z wiersza B-057. Pracuj tylko na własnej gałęzi w osobnym worktree. Bez push, scalania, telefonów, zmian ustawień projektu, pakietów, asmdef i danych świata. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g9-progi-s25`. Po pracy zwolnij go tą samą komendą z -Release zamiast -Acquire. Wszystkie procesy na pierwszym planie.

Porównaj ten sam przebieg przed i po, także visual-qa High clear i overcast. Obejrzyj PNG. Zapisz SHA, wersję danych, parametry, wyniki i dowody w `artifacts/codex-g9-progi-s25/WYNIKI.md` oraz obok raportu. Po każdym kroku dopisz STATUS.md z następną komendą i zrób commit WIP.
