# g16-firma-s25 · B-324 · Własna firma

Fala 16 · L (WORKING_VALUE). Cel gracza — Prowadzić osobne przedsiębiorstwa na jednym komputerze.
Zależności S22 — B-320. Dodatkowo B-322 dla wspólnych danych. Start po scaleniu poprzedników przez lidera.

## Zakres
Punkty odniesienia w game/Assets/_Project — `Gameplay/GameBootstrap.cs`, `Gameplay/DeliveryLedger.cs`. Poza listą zapisu tylko odczyt.
Rozdziel katalogi zapisu B-320 po trwałym ID profilu. Przełącz razem księgę, checkpoint i paragony B-322. Sprawdź powrót do pierwszej firmy oraz izolację kosztów.

D102 obowiązuje. Waluta PLN, stała cena paliwa z pliku ustawień, nowe oferty klienta po 3 opłaconych dostawach, jeden profil = jedna firma, raport o północy czasu symulacji. Wszystkie wartości zmienne w danych bez rekompilacji. Plik EconomySettings.json należy do B-322.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/CompanyProfile.cs`
- `game/Assets/_Project/Gameplay/CompanyProfile.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave16CompanyProfileTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave16CompanyProfileTests.cs.meta`

## Odbiór
Załóż dwa profile o takiej samej nazwie wyświetlanej. Zmiana firmy przełącza saldo, kurs i historię według ID. Po restarcie żaden kwit nie przechodzi między profilami.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g16-firma-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g16-firma-s25`. Dołącz XML i przypadki graniczne. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-324 w docs/owner/BACKLOG-S22.md oraz docs/11_DECYZJE_WLASCICIELA.md. Bez importu świata, zmian ustawień projektu, pakietów, asmdef, wspólnych scen i prefabów oraz kasowania meta. Generuj próby kodem. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g16-firma-s25/WYNIKI.md. Bez push i scalania.
