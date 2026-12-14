# g16-klient-s25 · B-323 · Stali klienci

Fala 16 · M (WORKING_VALUE). Cel gracza — Otwierać kolejne oferty dzięki udanym dostawom.
Zależności S22 — B-308, B-320. Dodatkowo B-322 dla wspólnych danych. Start po scaleniu poprzedników przez lidera.

## Zakres
Punkty odniesienia w game/Assets/_Project — + `Gameplay/CompanyDirectory.cs`, `Gameplay/DeliveryLedger.cs`. Poza listą zapisu tylko odczyt.
Powiąż kwity B-320 ze stabilnym ID z CompanyDirectory. Pobierz próg z ustawień B-322. Sprawdź stan po dwóch i trzech dostawach, duplikat, kurs oczekujący i zmianę progu w danych.

D102 obowiązuje. Waluta PLN, stała cena paliwa z pliku ustawień, nowe oferty klienta po 3 opłaconych dostawach, jeden profil = jedna firma, raport o północy czasu symulacji. Wszystkie wartości zmienne w danych bez rekompilacji. Plik EconomySettings.json należy do B-322.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/CustomerOffers.cs`
- `game/Assets/_Project/Gameplay/CustomerOffers.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave16CustomerOffersTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave16CustomerOffersTests.cs.meta`

## Odbiór
Dla progu testowego licz unikatowe opłacone GUID u danego klienta. Poniżej progu oferta zamknięta, na progu otwarta także po restarcie. Inny klient bez zmian.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g16-klient-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g16-klient-s25`. Dołącz XML i przypadki graniczne. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-323 w docs/owner/BACKLOG-S22.md oraz docs/11_DECYZJE_WLASCICIELA.md. Bez importu świata, zmian ustawień projektu, pakietów, asmdef, wspólnych scen i prefabów oraz kasowania meta. Generuj próby kodem. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g16-klient-s25/WYNIKI.md. Bez push i scalania.
