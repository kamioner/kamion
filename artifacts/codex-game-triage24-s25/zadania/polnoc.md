# g24-polnoc-s25 · B-603 · Odtworzyć puste dni w historii firmy po przeskoku czasu przez kilka północy

Fala 24 · M (WORKING_VALUE). Cel gracza — Rozliczyć także dni bez kursów.
Start od ca6bca8dd. Bez zależności od pozostałych kart fali.
D102 · Jeden profil to jedna firma. Kwoty w PLN, stała cena paliwa z danych, oferty stałego klienta po trzech udanych opłaconych dostawach. Raport o północy czasu symulacji. Parametry ekonomii w danych.

## Zakres
Tylko odczyt względem game/Assets/_Project — `Gameplay/CashReconciliation.cs`.
Dodaj CompanyDaySeries jako czystą projekcję dla jednej firmy. Przyjmij dzień otwarcia, saldo, pełny dziennik CashEvent oraz bieżący czas symulacji. Wypełnij każdy zakończony dzień do ostatniej północy. Audit wymaga listy zamknięć, więc odróżnij saldo wyliczone od obserwowanego. Nie dopisuj fikcyjnych kwitów.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/CompanyDaySeries.cs`
- `game/Assets/_Project/Gameplay/CompanyDaySeries.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave24B603Tests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave24B603Tests.cs.meta`

## Odbiór
Tabela dzień, otwarcie, ID, zamknięcie i źródło salda. Porównaj skok przez kilka północy z przejściem dzień po dniu. Pusty dzień przenosi saldo, kwit dokładnie o północy należy do kolejnego dnia, ponowny odczyt niczego nie dubluje.

Przed Unity sprawdź PHONE_RUN i poczekaj na zwolnienie blokady. Zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g24-polnoc-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g24-polnoc-s25`. Dołącz XML. Dla zmian wizualnych wykonaj visual-qa przed i po na High w clear i overcast i obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-603 w docs/owner/BACKLOG-S25.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem. Dane syntetyczne oznacz WORKING_VALUE. Bez zmian ProjectSettings, Packages, asmdef, scen, prefabów, kasowania meta, push i scalania. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g24-polnoc-s25/WYNIKI.md.
