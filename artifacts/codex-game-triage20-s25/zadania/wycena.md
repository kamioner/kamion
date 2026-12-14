# g20-wycena-s25 · B-506 · Odtworzyć dawną wycenę po zmianie ceny paliwa w danych

Fala 20 · S (WORKING_VALUE). Cel gracza — Odtworzyć dawną wycenę po zmianie ceny paliwa w danych.
Zależności S24 — B-407, D102. Start niezależny na bazie po fali 19. Bez nowej decyzji właściciela.

## Zakres
Punkt odniesienia w repozytorium game/Assets/_Project/Gameplay/FuelQuote.cs. Sprawdź istniejące testy. Jeśli pokrywają cały przypadek, zgłoś liderowi nazwę testu. Dodaj samodzielną regułę oraz próbę EditMode na danych w pamięci. Podłączenie do gry zostaje u lidera.
Poza listą zapisu tylko odczyt. Bez zmian UI, ruchu AI i wspólnego bootstrapu.

Zachowaj wynik FuelQuote.Calculate sprzed zmiany wraz z identyfikatorem wersji. Przetestuj zmianę kultury procesu przy odtworzeniu i przywróć kulturę po teście. Nie wprowadzaj reguły zaokrąglania.
D102 obowiązuje. PLN, stała cena paliwa z danych, nowe oferty po 3 opłaconych dostawach klienta, jedna firma na profil, raport o północy symulacji. Parametry pobieraj z danych. Bez zapisu do profilu.

Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/QuoteArchive.cs`
- `game/Assets/_Project/Gameplay/QuoteArchive.cs.meta`
- `game/Assets/_Project/Tests/EditMode/S24QuoteArchiveTests.cs`
- `game/Assets/_Project/Tests/EditMode/S24QuoteArchiveTests.cs.meta`

## Odbiór
Zapisz w pamięci wersję cennika, PLN, litry i cenę jednostkową jako decimal przy wycenie. Po zmianie danych stara kalkulacja pozostaje identyczna, nowa korzysta z nowej ceny. Brak wersji oznacz jawnie. Bez obciążania salda.

Parametry prób oznacz WORKING_VALUE. Przed Unity sprawdź PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g20-wycena-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g20-wycena-s25`. Dołącz XML i ślad przypadku granicznego.
Przy zmianie obrazu wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i B-506 w docs/owner/BACKLOG-S24.md oraz docs/11_DECYZJE_WLASCICIELA.md. Bez importu świata, zmian ProjectSettings, Packages, asmdef, zasobów wspólnych i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g20-wycena-s25/WYNIKI.md. Bez push i scalania.
