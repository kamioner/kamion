# g16-koszt-s25 · B-322 · Koszt paliwa

Fala 16 · M (WORKING_VALUE). Cel gracza — Ocenić zysk z przewozu po zakupie paliwa.
Zależności S22 — B-310, B-319. Start po scaleniu poprzedników przez lidera.

## Zakres
Punkty odniesienia w game/Assets/_Project — `Gameplay/DeliveryLedger.cs`, + `Gameplay/DeliveryReceipt.cs`. Poza listą zapisu tylko odczyt.
Dostarcz wspólny plik ustawień D102 i odczyt dla kolejnych kart. Użyj decimal i faktycznie dolanej objętości RefuelVolume. Zapisuj cenę z chwili zakupu, ID paragonu, GUID i czas. Udostępnij saldo netto i listę kosztów dla katalogu firmy. Sprawdź zmianę ceny po restarcie.

D102 obowiązuje. Waluta PLN, stała cena paliwa z pliku ustawień, nowe oferty klienta po 3 opłaconych dostawach, jeden profil = jedna firma, raport o północy czasu symulacji. Wszystkie wartości zmienne w danych bez rekompilacji. Plik EconomySettings.json należy do B-322.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/FuelLedger.cs`
- `game/Assets/_Project/Gameplay/FuelLedger.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave16FuelLedgerTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave16FuelLedgerTests.cs.meta`
- `game/Assets/_Project/Gameplay/Resources/EconomySettings.json`
- `game/Assets/_Project/Gameplay/Resources/EconomySettings.json.meta`

## Odbiór
Dla zadanej ceny i objętości zaksięguj jeden paragon mimo powtórzenia ID. Zysk kursu odpowiada wypłacie minus suma przypisanych paragonów. Obcy kurs nie zmienia wyniku.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g16-koszt-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g16-koszt-s25`. Dołącz XML i przypadki graniczne. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-322 w docs/owner/BACKLOG-S22.md oraz docs/11_DECYZJE_WLASCICIELA.md. Bez importu świata, zmian ustawień projektu, pakietów, asmdef, wspólnych scen i prefabów oraz kasowania meta. Generuj próby kodem. Dane prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g16-koszt-s25/WYNIKI.md. Bez push i scalania.
