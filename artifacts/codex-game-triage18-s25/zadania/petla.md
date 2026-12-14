# g18-petla-s25 · B-401 · Kursor pętli

Fala 18 · M (WORKING_VALUE). Cel gracza — Wrócić do Białegostoku bez utraty dalszej trasy.
Zależności S23 — ADR 0288. Decyzja właściciela niewymagana dla tej próby.

## Zakres
Poza listą zapisu tylko odczyt. Punkt odniesienia `game/Assets/_Project/World/Runtime/Streaming/TileGraph.cs`.
Użyj indeksu wizyty, nie słownika z pojedynczą pozycją dla ID. Rozróżnij ponowiony komunikat i nową wizytę. D98 pozostaje bez zmian. Dostarcz samodzielny moduł C# i jego testy EditMode. Integracja ze sceną docelową zostaje poza kartą.

Przygotuj wejścia lokalnie w teście. Start niezależny od pozostałych kart. Do porównania użyj kolejno Białystok → S8 → Jeżewo → DW671 → Tykocin → Białystok → S8. Numeruj wizyty od zera. Wypisz w raporcie indeks, ID i wynik własnej reguły. Zachowaj też osobną próbę graniczną z odbioru. Przeczytaj ADR 0288. Nie zmieniaj trasy domyślnej ani ostrzeżenia D98.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/World/Runtime/Streaming/LapCursor.cs`
- `game/Assets/_Project/World/Runtime/Streaming/LapCursor.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave18LapCursorTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave18LapCursorTests.cs.meta`

## Odbiór
Na grafie Białystok → S8 → Jeżewo → DW671 → Tykocin → Białystok → S8 rozróżnij kolejne wystąpienia tego samego kafla. Powtórzony sygnał wejścia nie przesuwa kursora, po domknięciu pętli wskazuje on drugi wyjazd na S8.

Porównaj stan przed i po na tych samych wejściach. Przed wdrożeniem sprawdź istniejące testy. Jeśli pokrywają cały przypadek, zgłoś liderowi nazwę testu i dowód zamiast powielać rozwiązanie. Parametry syntetyczne oznacz WORKING_VALUE, niepotwierdzone fakty UNVERIFIED.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g18-petla-s25`. Jeden proces Unity na katalog. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g18-petla-s25`. Dołącz XML. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, docs/11* i B-401 w docs/owner/BACKLOG-S23.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych danych, kasowania meta, cudzych marek i źródeł Google. Polecenia na pierwszym planie. Bez zapisu do Data/raw/derived i Data/Regions/*/generated. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g18-petla-s25/WYNIKI.md. Bez push i scalania.
