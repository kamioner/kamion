# g25-firma-s25 · B-608 · Zachować historyczne nazwy firm na kwitach po zmianie nazwy profilu

Fala 25 · M (WORKING_VALUE). Cel gracza — Powiąż nazwę firmy z chwilą wystawienia kwitu.
Start od 625905a21. Bez zależności od innych kart fali.
D102 · Jeden profil = jedna firma. PLN, stała cena paliwa z danych, oferty klienta po trzech opłaconych dostawach, raport o północy symulacji.

## Zakres
Tylko odczyt — `game/Assets/_Project/Gameplay/DeliveryReceipt.cs`.
Dodaj niemutowalny ReceiptCompanyHistory z eksportem i odtworzeniem wpisów po stabilnym ID profilu i DeliveryId. Pobierz nazwę przy wystawieniu, obsłuż ponowienie i konflikt. Zachowaj format istniejącego zapisu.


Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/ReceiptCompanyHistory.cs`
- `game/Assets/_Project/Gameplay/ReceiptCompanyHistory.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave25B608Tests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave25B608Tests.cs.meta`

## Odbiór
Po zmianie A na B i odtworzeniu historii pierwszy kwit pokazuje A, drugi B. Obcy profil nie widzi wpisów. Stary kwit bez nazwy pokazuje brak danych. Udokumentuj punkt przyszłego podłączenia do zapisu.


Przed Unity poczekaj na zwolnienie PHONE_RUN. Zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g25-firma-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. Dołącz XML. Dla prób wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG. W finally wykonaj `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g25-firma-s25`.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-608 w docs/owner/BACKLOG-S25.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, dane syntetyczne oznacz WORKING_VALUE. Bez zmian ProjectSettings, Packages, asmdef, scen, prefabów, Data/raw/derived i generated, kasowania meta, push i scalania. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g25-firma-s25/WYNIKI.md.
