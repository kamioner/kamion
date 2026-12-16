# g26-polnoc-s25 · B-704 · Rozliczyć kurs zakończony dokładnie o północy symulacji

Fala 26 · M (WORKING_VALUE). Cel gracza — Rozpoznaj dzień wpływu, gdy rozładunek kończy się o 00:00.
Start od 24702b62f lub potomka. Bez zależności od innych kart fali.
D102 · Jeden profil = jedna firma. PLN, stała cena paliwa z pliku, nowe oferty klienta po 3 opłaconych dostawach, raport o północy symulacji. Parametry z Gameplay/Resources/EconomySettings.json, bez stałych w kodzie.

## Zakres
Tylko odczyt — `game/Assets/_Project/Gameplay/CompanyDaySeries.cs`, `game/Assets/_Project/Gameplay/CashReconciliation.cs`, `game/Assets/_Project/Gameplay/DeliveryLedger.cs`.
Dodaj MidnightSettlement. Zbuduj projekcję potwierdzonej wypłaty na CashEvent ze stabilnym ID i czasem symulacji. Oddziel zaksięgowanie od widoczności w Project, który zwraca wyłącznie zamknięte dni. Nie twórz drugiej księgi. Opisz punkt podłączenia przez lidera, bez zmian widoku i bootstrapu.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/MidnightSettlement.cs`
- `game/Assets/_Project/Gameplay/MidnightSettlement.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave26B704Tests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave26B704Tests.cs.meta`

## Odbiór
Porównaj osobne wypłaty jeden tick przed granicą, na niej i tick po niej. Na granicy tylko pierwsza zamyka stary dzień. Po kolejnej północy dwie pozostałe są w nowym. Powtórzenie ID nie zmienia sumy; pauza nie zamyka dnia.

Poczekaj na zwolnienie PHONE_RUN. Przed Unity zajmij slot `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g26-polnoc-s25`. Po udanym zajęciu uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`, dołącz XML. Jeden proces Unity na projekt. W finally zwolnij `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g26-polnoc-s25`. Dla zmian wizualnych wykonaj visual-qa przed i po (High, clear i overcast), obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-704 w docs/owner/BACKLOG-S26.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, dane prób oznacz WORKING_VALUE. Bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych scen, prefabów, kasowania meta i zapisu do Data. Bez cudzych marek i usług mapowych Google. Tylko pierwszy plan. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g26-polnoc-s25/WYNIKI.md. Bez push i scalania.
