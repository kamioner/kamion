# B-113 · Koszt widoku przez przednią szybę

Zadanie `codex-g9-szyba-s25` · M (WORKING_VALUE) · [Backlog S21](../../../docs/owner/BACKLOG-S21.md) · otwarty zakres pomiaru, próba pomocnicza PC według D73. Wynik mobilny pozostaje UNVERIFIED.

## Praca

Na G3-A Low z wnętrza porównaj koszt przebiegu szkła z diagnostycznym wyłączeniem. Jeśli dominuje odbicie, przenieś obliczenia niezależne od piksela poza fragment w wariancie Low. Zachowaj tint i Fresnela.

## Odbiór

Pokaż powtórzenia GPU tej samej sekwencji i rozrzut. Przyjmij zmianę tylko przy zysku ponad rozrzut, bez utraty kontrastu znaków, odbić przy słupku i czytelności wskaźników. Bez zmiany skali obrazu.

## Wyłączny zakres zapisu

- `game/Assets/_Project/Rendering/Shaders/TruckGlass.shader`

Jeśli poprawka zależy od objawu, najpierw go odtwórz. Gdy brak reprodukcji, zachowaj dowód i nie zmieniaj zachowania gry. Przyczyny poza zakresem zgłoś liderowi. Brak danych oznacz UNVERIFIED.

## Wykonanie

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i ADR z wiersza B-113. Pracuj tylko na własnej gałęzi w osobnym worktree. Bez push, scalania, telefonów, zmian ustawień projektu, pakietów, asmdef i danych świata. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g9-szyba-s25`. Po pracy zwolnij go tą samą komendą z -Release zamiast -Acquire. Wszystkie procesy na pierwszym planie.

Porównaj ten sam przebieg przed i po, także visual-qa High clear i overcast. Obejrzyj PNG. Zapisz SHA, wersję danych, parametry, wyniki i dowody w `artifacts/codex-g9-szyba-s25/WYNIKI.md` oraz obok raportu. Po każdym kroku dopisz STATUS.md z następną komendą i zrób commit WIP.
