# g18-biegi-s25 · B-412 · Oscylacja biegów AMT

Fala 18 · S (WORKING_VALUE). Cel gracza — Uniknąć ciągłego przełączania biegów na podjeździe.
Zależności S23 — ślad AMT. Decyzja właściciela niewymagana dla tej próby.

## Zakres
Poza listą zapisu tylko odczyt. Punkt odniesienia `game/Assets/_Project/Vehicle/Physics/Components/AmtController.cs`.
Detektor jedynie analizuje ślad. Zapisz bieg, tryb, żądanie i kolejność zmian. Nie reguluj istniejącego zabezpieczenia AMT. Dostarcz samodzielny moduł C# i jego testy EditMode. Integracja ze sceną docelową zostaje poza kartą.

Przygotuj wejścia lokalnie w teście. Start niezależny od pozostałych kart.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Vehicle/Physics/Components/ShiftHunt.cs`
- `game/Assets/_Project/Vehicle/Physics/Components/ShiftHunt.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave18ShiftHuntTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave18ShiftHuntTests.cs.meta`

## Odbiór
Dodaj do prób AMT detektor sekwencji góra–dół–góra bez zmiany żądania kierowcy. Ślad z oscylacją daje jedno zgłoszenie z numerami biegów, redukcja po kickdownie i ręczna zmiana nie dają żadnego.

Porównaj stan przed i po na tych samych wejściach. Przed wdrożeniem sprawdź istniejące testy. Jeśli pokrywają cały przypadek, zgłoś liderowi nazwę testu i dowód zamiast powielać rozwiązanie. Parametry syntetyczne oznacz WORKING_VALUE, niepotwierdzone fakty UNVERIFIED.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g18-biegi-s25`. Jeden proces Unity na katalog. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g18-biegi-s25`. Dołącz XML. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, docs/11* i B-412 w docs/owner/BACKLOG-S23.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych danych, kasowania meta, cudzych marek i źródeł Google. Polecenia na pierwszym planie. Bez zapisu do Data/raw/derived i Data/Regions/*/generated. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g18-biegi-s25/WYNIKI.md. Bez push i scalania.
