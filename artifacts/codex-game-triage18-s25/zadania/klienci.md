# g18-klienci-s25 · B-405 · Historia klientów

Fala 18 · M (WORKING_VALUE). Cel gracza — Sprawdzić komu firma już dowoziła towar.
Zależności S23 — D102. Decyzja właściciela niewymagana dla tej próby.

## Zakres
Poza listą zapisu tylko odczyt. Punkt odniesienia `game/Assets/_Project/Gameplay/DeliveryLedger.cs`.
Przyjmij Snapshot i słownik definicji. Ustal kolejność według ostatniej potwierdzonej wpłaty w śladzie, bez zgadywania daty z GUID. Jeśli potrzebna, podaj kolejność potwierdzeń oddzielnie. Dostarcz samodzielny moduł C# i jego testy EditMode. Integracja ze sceną docelową zostaje poza kartą.

Przygotuj wejścia lokalnie w teście. Start niezależny od pozostałych kart. D102 przewiduje PLN, stałą cenę paliwa z pliku ustawień, nowe oferty klienta po 3 opłaconych dostawach, jedną firmę na profil i raport o północy symulacji. Parametry pochodzą z danych. Bez zmian plików ekonomii i zależności od implementacji fali 16.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/PaidClients.cs`
- `game/Assets/_Project/Gameplay/PaidClients.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave18PaidClientsTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave18PaidClientsTests.cs.meta`

## Odbiór
Zbuduj zestawienie ostatnio obsłużonych klientów z historii i mapy definicja→klient. Dwie definicje tego samego klienta dają jeden wiersz z sumą PLN. Pomiń nieopłacony kurs, osieroconą wpłatę pokaż osobno. Saldo bez zmian.

Porównaj stan przed i po na tych samych wejściach. Przed wdrożeniem sprawdź istniejące testy. Jeśli pokrywają cały przypadek, zgłoś liderowi nazwę testu i dowód zamiast powielać rozwiązanie. Parametry syntetyczne oznacz WORKING_VALUE, niepotwierdzone fakty UNVERIFIED.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g18-klienci-s25`. Jeden proces Unity na katalog. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g18-klienci-s25`. Dołącz XML. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, docs/11* i B-405 w docs/owner/BACKLOG-S23.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych danych, kasowania meta, cudzych marek i źródeł Google. Polecenia na pierwszym planie. Bez zapisu do Data/raw/derived i Data/Regions/*/generated. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g18-klienci-s25/WYNIKI.md. Bez push i scalania.
