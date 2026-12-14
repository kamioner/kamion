# g18-wylot-s25 · B-411 · Drożność wylotu

Fala 18 · M (WORKING_VALUE). Cel gracza — Przejechać skrzyżowanie bez utknięcia za AI.
Zależności S23 — D103, sygnały testowe. Decyzja właściciela niewymagana dla tej próby.

## Zakres
Poza listą zapisu tylko odczyt. Punkt odniesienia `game/Assets/_Project/Gameplay/DrivingLabLayout.cs`.
Rozróżnij oczekiwanie, zajęcie i opuszczenie łącznika. Użyj syntetycznej fazy. Brak danych przed wjazdem zatrzymuje AI. Nie zmieniaj śladów B-187. Dostarcz samodzielny moduł C# i jego testy EditMode. Integracja ze sceną docelową zostaje poza kartą.

Przygotuj wejścia lokalnie w teście. Start niezależny od pozostałych kart. D103 ogranicza AI do laboratorium, bez pieszych i zaparkowanych samochodów. Użyj wyłącznie syntetycznych śladów. Integrację zacznij w osobnym zadaniu po B-334/335. Nie podłączaj modułów Traffic*.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/SignalExit.cs`
- `game/Assets/_Project/Gameplay/SignalExit.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave18SignalExitTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave18SignalExitTests.cs.meta`

## Odbiór
Na makiecie z sygnalizatorem AI czeka mimo zielonego przy zajętym wylocie. Po zwolnieniu wjeżdża raz, a po zmianie na czerwone opuszcza skrzyżowanie. Następne auto czeka przed linią. Porównaj ślad z docs/traffic/B-187.md do pierwszego enter. Kontynuuj symulację obu aut po enter.

Porównaj stan przed i po na tych samych wejściach. Przed wdrożeniem sprawdź istniejące testy. Jeśli pokrywają cały przypadek, zgłoś liderowi nazwę testu i dowód zamiast powielać rozwiązanie. Parametry syntetyczne oznacz WORKING_VALUE, niepotwierdzone fakty UNVERIFIED.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g18-wylot-s25`. Jeden proces Unity na katalog. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g18-wylot-s25`. Dołącz XML. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, docs/11* i B-411 w docs/owner/BACKLOG-S23.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych danych, kasowania meta, cudzych marek i źródeł Google. Polecenia na pierwszym planie. Bez zapisu do Data/raw/derived i Data/Regions/*/generated. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g18-wylot-s25/WYNIKI.md. Bez push i scalania.
