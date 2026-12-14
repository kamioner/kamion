# g18-luka-s25 · B-410 · Wyjazd z Dojlid

Fala 18 · M (WORKING_VALUE). Cel gracza — Wyjechać zestawem z firmy w lukę między autami.
Zależności S23 — D103, ślady syntetyczne. Decyzja właściciela niewymagana dla tej próby.

## Zakres
Poza listą zapisu tylko odczyt. Punkt odniesienia `game/Assets/_Project/Gameplay/DrivingLabLayout.cs`.
Gracz wyjeżdża, AI jedzie drogą główną. Dla nieznanej zajętości nie zgłaszaj wolnej luki. Zbadaj styk przedziałów. Dostarcz samodzielny moduł C# i jego testy EditMode. Integracja ze sceną docelową zostaje poza kartą.

Przygotuj wejścia lokalnie w teście. Start niezależny od pozostałych kart. D103 ogranicza AI do laboratorium, bez pieszych i zaparkowanych samochodów. Użyj wyłącznie syntetycznych śladów. Integrację zacznij w osobnym zadaniu po B-334/335. Nie podłączaj modułów Traffic*.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/MergeGap.cs`
- `game/Assets/_Project/Gameplay/MergeGap.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave18MergeGapTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave18MergeGapTests.cs.meta`

## Odbiór
Na testowym wyjeździe z Dojlid porównaj przedziały zajęcia pasa przez AI i cały zestaw gracza. Luka wystarczająca tylko dla kabiny odpada. Po przejeździe ostatniego auta wskaż wolny przedział także dla naczepy.

Porównaj stan przed i po na tych samych wejściach. Przed wdrożeniem sprawdź istniejące testy. Jeśli pokrywają cały przypadek, zgłoś liderowi nazwę testu i dowód zamiast powielać rozwiązanie. Parametry syntetyczne oznacz WORKING_VALUE, niepotwierdzone fakty UNVERIFIED.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g18-luka-s25`. Jeden proces Unity na katalog. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g18-luka-s25`. Dołącz XML. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, docs/11* i B-410 w docs/owner/BACKLOG-S23.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych danych, kasowania meta, cudzych marek i źródeł Google. Polecenia na pierwszym planie. Bez zapisu do Data/raw/derived i Data/Regions/*/generated. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g18-luka-s25/WYNIKI.md. Bez push i scalania.
