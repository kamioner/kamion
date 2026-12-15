# g26-wynik-s25 · B-705 · Pokazać wynik kursu w PLN po odjęciu kosztu paliwa z danych

Fala 26 · M (WORKING_VALUE). Cel gracza — Odczytaj z kwitu, ile zostało po tankowaniu.
Start od 24702b62f lub potomka. Bez zależności od innych kart fali.
D102 · Jeden profil = jedna firma. PLN, stała cena paliwa z pliku, nowe oferty klienta po 3 opłaconych dostawach, raport o północy symulacji. Parametry z Gameplay/Resources/EconomySettings.json, bez stałych w kodzie.

## Zakres
Tylko odczyt — `game/Assets/_Project/Gameplay/FuelLedger.cs`, `game/Assets/_Project/Gameplay/DeliveryReceipt.cs`.
Dodaj TripNetSummary. Przygotuj model tekstowy dla widoku kwitu: zapłata, koszt paragonów tego DeliveryId i wynik PLN. Oprzyj się na Snapshot.Profit, zachowaj decimal i historyczne ceny zakupu. Formatowanie polskie dopiero przy prezentacji. Opisz punkt podłączenia przez lidera, bez zmian widoku i bootstrapu.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/TripNetSummary.cs`
- `game/Assets/_Project/Gameplay/TripNetSummary.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave26B705Tests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave26B705Tests.cs.meta`

## Odbiór
Pokaż tekst dla zysku, straty, kursu bez zakupów i Pending (brak wyniku, nie zero). Zmień cenę w kopii danych, dodaj zakup innego kursu i potwierdź niezmienność starego wyniku. Przedstaw rachunek kontrolny.

Poczekaj na zwolnienie PHONE_RUN. Przed Unity zajmij slot `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g26-wynik-s25`. Po udanym zajęciu uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`, dołącz XML. Jeden proces Unity na projekt. W finally zwolnij `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g26-wynik-s25`. Dla zmian wizualnych wykonaj visual-qa przed i po (High, clear i overcast), obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-705 w docs/owner/BACKLOG-S26.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, dane prób oznacz WORKING_VALUE. Bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych scen, prefabów, kasowania meta i zapisu do Data. Bez cudzych marek i usług mapowych Google. Tylko pierwszy plan. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g26-wynik-s25/WYNIKI.md. Bez push i scalania.
