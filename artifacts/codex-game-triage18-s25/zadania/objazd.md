# g18-objazd-s25 · B-414 · Zapis wizyty

Fala 18 · M (WORKING_VALUE). Cel gracza — Zachować plan objazdu po zamknięciu gry.
Zależności S23 — lokalne ID wizyt. Decyzja właściciela niewymagana dla tej próby.

## Zakres
Poza listą zapisu tylko odczyt. Punkt odniesienia `game/Assets/_Project/Core/DriveCheckpoint.cs`.
Użyj prywatnego katalogu testowego i oddzielnej wersji formatu. Nie dotykaj profilu użytkownika. Dodaj odczyt indeksu spoza listy. Dostarcz samodzielny moduł C# i jego testy EditMode. Integracja ze sceną docelową zostaje poza kartą.

Przygotuj wejścia lokalnie w teście. Start niezależny od pozostałych kart.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Core/RouteBookmark.cs`
- `game/Assets/_Project/Core/RouteBookmark.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave18RouteBookmarkTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave18RouteBookmarkTests.cs.meta`

## Odbiór
Zapisz w osobnym pliku tymczasowego profilu uporządkowane ID przystanków z powtórzeniami i indeks wizyty. Po odczycie drugie wystąpienie nadal jest drugie. Uszkodzenie planu nie zmienia checkpointu jazdy.

Porównaj stan przed i po na tych samych wejściach. Przed wdrożeniem sprawdź istniejące testy. Jeśli pokrywają cały przypadek, zgłoś liderowi nazwę testu i dowód zamiast powielać rozwiązanie. Parametry syntetyczne oznacz WORKING_VALUE, niepotwierdzone fakty UNVERIFIED.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g18-objazd-s25`. Jeden proces Unity na katalog. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g18-objazd-s25`. Dołącz XML. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, docs/11* i B-414 w docs/owner/BACKLOG-S23.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych danych, kasowania meta, cudzych marek i źródeł Google. Polecenia na pierwszym planie. Bez zapisu do Data/raw/derived i Data/Regions/*/generated. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g18-objazd-s25/WYNIKI.md. Bez push i scalania.
