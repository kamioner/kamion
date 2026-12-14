# g18-mleczarnia-s25 · B-408 · Stanowiska w Zambrowie

Fala 18 · S (WORKING_VALUE). Cel gracza — Wybrać właściwe stanowisko mleczarni w Zambrowie.
Zależności S23 — Zambrów A, dane testowe. Decyzja właściciela niewymagana dla tej próby.

## Zakres
Poza listą zapisu tylko odczyt. Punkt odniesienia `game/Assets/_Project/Gameplay/DeliveryFlow.cs`.
Przeczytaj research/podlasie/zambrow/WYNIKI.md, punkt A. Zbuduj macierz operacja × ładunek × stanowisko. Wartość nieznana nie może otwierać stanowiska. Dostarcz samodzielny moduł C# i jego testy EditMode. Integracja ze sceną docelową zostaje poza kartą.

Przygotuj wejścia lokalnie w teście. Start niezależny od pozostałych kart. Firma fikcyjna. Geometria i dostęp HGV pozostają UNVERIFIED.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/DockModes.cs`
- `game/Assets/_Project/Gameplay/DockModes.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave18DockModesTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave18DockModesTests.cs.meta`

## Odbiór
W fikcyjnym zakładzie rozdziel przyjęcie mleka z cysterny i wydanie palet chłodni. Zamiana stanowisk odrzuca obie operacje. Poprawne kombinacje zwracają osobne ID miejsca i kierunek przepływu.

Porównaj stan przed i po na tych samych wejściach. Przed wdrożeniem sprawdź istniejące testy. Jeśli pokrywają cały przypadek, zgłoś liderowi nazwę testu i dowód zamiast powielać rozwiązanie. Parametry syntetyczne oznacz WORKING_VALUE, niepotwierdzone fakty UNVERIFIED.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g18-mleczarnia-s25`. Jeden proces Unity na katalog. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g18-mleczarnia-s25`. Dołącz XML. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, docs/11* i B-408 w docs/owner/BACKLOG-S23.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych danych, kasowania meta, cudzych marek i źródeł Google. Polecenia na pierwszym planie. Bez zapisu do Data/raw/derived i Data/Regions/*/generated. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g18-mleczarnia-s25/WYNIKI.md. Bez push i scalania.
