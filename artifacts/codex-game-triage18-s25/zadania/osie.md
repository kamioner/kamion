# g18-osie-s25 · B-402 · Ochrona kafli pod osiami

Fala 18 · M (WORKING_VALUE). Cel gracza — Nie stracić podłoża pod naczepą na granicy wsi.
Zależności S23 — ślady osi. Decyzja właściciela niewymagana dla tej próby.

## Zakres
Poza listą zapisu tylko odczyt. Punkt odniesienia `game/Assets/_Project/World/Runtime/Streaming/StreamingPolicy.cs`.
Zwracaj zestaw chroniony niezależny od kolejności osi. Dodaj próbę, w której oś leży dokładnie na granicy. Dostarcz samodzielny moduł C# i jego testy EditMode. Integracja ze sceną docelową zostaje poza kartą.

Przygotuj wejścia lokalnie w teście. Start niezależny od pozostałych kart. Do porównania użyj kolejno Białystok → S8 → Jeżewo → DW671 → Tykocin → Białystok → S8. Numeruj wizyty od zera. Wypisz w raporcie indeks, ID i wynik własnej reguły. Zachowaj też osobną próbę graniczną z odbioru. Przeczytaj ADR 0288. Nie zmieniaj trasy domyślnej ani ostrzeżenia D98.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/World/Runtime/Streaming/AxleResidency.cs`
- `game/Assets/_Project/World/Runtime/Streaming/AxleResidency.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave18AxleResidencyTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave18AxleResidencyTests.cs.meta`

## Odbiór
Podaj osobne zbiory kafli pod osiami ciągnika i naczepy. Przy przejeździe A→B i cofnięciu B→A oba pozostają chronione przed zwolnieniem do zejścia ostatniej osi. Bez naczepy A odzyskuje zwykły priorytet.

Porównaj stan przed i po na tych samych wejściach. Przed wdrożeniem sprawdź istniejące testy. Jeśli pokrywają cały przypadek, zgłoś liderowi nazwę testu i dowód zamiast powielać rozwiązanie. Parametry syntetyczne oznacz WORKING_VALUE, niepotwierdzone fakty UNVERIFIED.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g18-osie-s25`. Jeden proces Unity na katalog. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g18-osie-s25`. Dołącz XML. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, docs/11* i B-402 w docs/owner/BACKLOG-S23.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych danych, kasowania meta, cudzych marek i źródeł Google. Polecenia na pierwszym planie. Bez zapisu do Data/raw/derived i Data/Regions/*/generated. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g18-osie-s25/WYNIKI.md. Bez push i scalania.
