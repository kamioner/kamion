# g18-zapas-s25 · B-415 · Zapas czasu na portalu

Fala 18 · S (WORKING_VALUE). Cel gracza — Wykryć zbyt późne doładowanie drogi przed zestawem.
Zależności S23 — ADR 0266, ślad w pamięci. Decyzja właściciela niewymagana dla tej próby.

## Zakres
Poza listą zapisu tylko odczyt. Punkt odniesienia `game/Assets/_Project/World/Runtime/Streaming/WorldStreamer.cs`.
Zastosuj jedną oś czasu, również gdy zdarzenia są dostarczone poza kolejnością. Sprawdź zerowy zapas i zmianę kierunku. Nie przerabiaj parsera klatek. Dostarcz samodzielny moduł C# i jego testy EditMode. Integracja ze sceną docelową zostaje poza kartą.

Przygotuj wejścia lokalnie w teście. Start niezależny od pozostałych kart. Do porównania użyj kolejno Białystok → S8 → Jeżewo → DW671 → Tykocin → Białystok → S8. Numeruj wizyty od zera. Wypisz w raporcie indeks, ID i wynik własnej reguły. Zachowaj też osobną próbę graniczną z odbioru. Przeczytaj ADR 0288. Nie zmieniaj trasy domyślnej ani ostrzeżenia D98. Przeczytaj ADR 0266. Podaj jednostkę czasu. Próba nie zamyka bramki Windows Player.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/World/Runtime/Streaming/PortalReserve.cs`
- `game/Assets/_Project/World/Runtime/Streaming/PortalReserve.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave18PortalReserveTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave18PortalReserveTests.cs.meta`

## Odbiór
Połącz chwile żądania, gotowości kolizji i dojazdu przedniej osi po ID portalu, kierunku i numerze wizyty. Policz zapas czasu jako dojazd minus gotowość. Spóźnienie daje wynik ujemny, brak gotowości osobny stan. Spóźniona odpowiedź z poprzedniego okrążenia nie maskuje braku.

Porównaj stan przed i po na tych samych wejściach. Przed wdrożeniem sprawdź istniejące testy. Jeśli pokrywają cały przypadek, zgłoś liderowi nazwę testu i dowód zamiast powielać rozwiązanie. Parametry syntetyczne oznacz WORKING_VALUE, niepotwierdzone fakty UNVERIFIED.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g18-zapas-s25`. Jeden proces Unity na katalog. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g18-zapas-s25`. Dołącz XML. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, docs/11* i B-415 w docs/owner/BACKLOG-S23.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych danych, kasowania meta, cudzych marek i źródeł Google. Polecenia na pierwszym planie. Bez zapisu do Data/raw/derived i Data/Regions/*/generated. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g18-zapas-s25/WYNIKI.md. Bez push i scalania.
