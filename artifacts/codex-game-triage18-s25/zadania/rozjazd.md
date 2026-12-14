# g18-rozjazd-s25 · B-403 · Zmiana odnogi

Fala 18 · M (WORKING_VALUE). Cel gracza — Po pomyłce na rozjeździe wczytać właściwą odnogę.
Zależności S23 — graf z rozjazdem. Decyzja właściciela niewymagana dla tej próby.

## Zakres
Poza listą zapisu tylko odczyt. Punkt odniesienia `game/Assets/_Project/World/Runtime/Streaming/RouteLinks.cs`.
Oznacz rewizję żądania i oddziel gotowy zasób od aktualnego celu. Przetestuj także zmianę celu z powrotem przed zakończeniem pierwszego pobrania. Dostarcz samodzielny moduł C# i jego testy EditMode. Integracja ze sceną docelową zostaje poza kartą.

Przygotuj wejścia lokalnie w teście. Start niezależny od pozostałych kart. Do porównania użyj kolejno Białystok → S8 → Jeżewo → DW671 → Tykocin → Białystok → S8. Numeruj wizyty od zera. Wypisz w raporcie indeks, ID i wynik własnej reguły. Zachowaj też osobną próbę graniczną z odbioru. Przeczytaj ADR 0288. Nie zmieniaj trasy domyślnej ani ostrzeżenia D98.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/World/Runtime/Streaming/BranchDemand.cs`
- `game/Assets/_Project/World/Runtime/Streaming/BranchDemand.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave18BranchDemandTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave18BranchDemandTests.cs.meta`

## Odbiór
Dla rozwidlenia wieś/miasto zmień cel podczas pobierania wsi. Spóźniona odpowiedź dla wsi nie zajmuje miejsca miasta w kolejce dalszych żądań. Wspólny dojazd ma jedno żądanie.

Porównaj stan przed i po na tych samych wejściach. Przed wdrożeniem sprawdź istniejące testy. Jeśli pokrywają cały przypadek, zgłoś liderowi nazwę testu i dowód zamiast powielać rozwiązanie. Parametry syntetyczne oznacz WORKING_VALUE, niepotwierdzone fakty UNVERIFIED.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g18-rozjazd-s25`. Jeden proces Unity na katalog. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g18-rozjazd-s25`. Dołącz XML. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, docs/11* i B-403 w docs/owner/BACKLOG-S23.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych danych, kasowania meta, cudzych marek i źródeł Google. Polecenia na pierwszym planie. Bez zapisu do Data/raw/derived i Data/Regions/*/generated. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g18-rozjazd-s25/WYNIKI.md. Bez push i scalania.
