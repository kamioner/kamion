# B-118 · Odbicia na szybach mijanych aut

Zadanie `codex-g9-szklo-aut-s25` · S (WORKING_VALUE) · [Backlog S21](../../../docs/owner/BACKLOG-S21.md) · otwarty zakres pomiaru, próba pomocnicza PC według D73. Wynik mobilny pozostaje UNVERIFIED.

## Praca

Wydziel pomiar szkła samochodów z planu B-118. Użyj stałego LOD i tych samych aut oglądanych pod słońce oraz z boku. Po zmierzeniu kosztu usuń zbędną pracę wariantu Low, jeśli jest mierzalna.

## Odbiór

Podaj czas GPU z rozrzutem i liczbę wywołań przed i po. Zostaw optymalizację tylko przy powtarzalnym zysku bez zaniku szyb, zmiany odcienia karoserii ani błysków w ruchu.

## Wyłączny zakres zapisu

- `game/Assets/_Project/Environment/Shaders/WorldCarGlass.shader`

Jeśli poprawka zależy od objawu, najpierw go odtwórz. Gdy brak reprodukcji, zachowaj dowód i nie zmieniaj zachowania gry. Przyczyny poza zakresem zgłoś liderowi. Brak danych oznacz UNVERIFIED.

## Wykonanie

Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i ADR z wiersza B-118. Pracuj tylko na własnej gałęzi w osobnym worktree. Bez push, scalania, telefonów, zmian ustawień projektu, pakietów, asmdef i danych świata. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-g9-szklo-aut-s25`. Po pracy zwolnij go tą samą komendą z -Release zamiast -Acquire. Wszystkie procesy na pierwszym planie.

Porównaj ten sam przebieg przed i po, także visual-qa High clear i overcast. Obejrzyj PNG. Zapisz SHA, wersję danych, parametry, wyniki i dowody w `artifacts/codex-g9-szklo-aut-s25/WYNIKI.md` oraz obok raportu. Po każdym kroku dopisz STATUS.md z następną komendą i zrób commit WIP.
