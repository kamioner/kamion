# g26-oferty-s25 · B-706 · Wrócić z kwitu trzeciej opłaconej dostawy do nowych ofert stałego klienta

Fala 26 · M (WORKING_VALUE). Cel gracza — Z kwitu przejdź do ofert właściwego stałego klienta.
Start od 24702b62f lub potomka. Bez zależności od innych kart fali.
D102 · Jeden profil = jedna firma. PLN, stała cena paliwa z pliku, nowe oferty klienta po 3 opłaconych dostawach, raport o północy symulacji. Parametry z Gameplay/Resources/EconomySettings.json, bez stałych w kodzie.

## Zakres
Tylko odczyt — `game/Assets/_Project/Gameplay/CustomerOffers.cs`, `game/Assets/_Project/Gameplay/DeliveryReceipt.cs`, `game/Assets/_Project/Gameplay/CompanyDirectory.cs`.
Dodaj ReceiptOfferReturn. Zwróć akcję powrotu z ID klienta i filtrem dostępnych ofert. Powiąż kwit z wpisem aktywnej księgi, definicję z bramą odbiorcy, po wypłacie odśwież CustomerOffers. Użyj IsUnlocked zamiast własnego licznika. Nie przyjmuj automatycznie nowego kursu. Opisz punkt podłączenia przez lidera, bez zmian widoku i bootstrapu.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/ReceiptOfferReturn.cs`
- `game/Assets/_Project/Gameplay/ReceiptOfferReturn.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave26B706Tests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave26B706Tests.cs.meta`

## Odbiór
Porównaj drugi, trzeci oczekujący i trzeci opłacony kurs. Tylko ostatni odblokowuje nowe oferty w tej sekwencji. Sprawdź ponowne otwarcie, innego klienta i pustą listę; brak kolejnej wypłaty. Nie wymagaj B-705.

Poczekaj na zwolnienie PHONE_RUN. Przed Unity zajmij slot `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g26-oferty-s25`. Po udanym zajęciu uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`, dołącz XML. Jeden proces Unity na projekt. W finally zwolnij `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g26-oferty-s25`. Dla zmian wizualnych wykonaj visual-qa przed i po (High, clear i overcast), obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-706 w docs/owner/BACKLOG-S26.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, dane prób oznacz WORKING_VALUE. Bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych scen, prefabów, kasowania meta i zapisu do Data. Bez cudzych marek i usług mapowych Google. Tylko pierwszy plan. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g26-oferty-s25/WYNIKI.md. Bez push i scalania.
