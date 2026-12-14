# g19-marza-s25 · B-424 · Wynik po koszcie paliwa

Fala 19 · M (WORKING_VALUE). Cel gracza — Porównać opłacalność dwóch ofert przed wyjazdem.
Zależności S23 — B-407, D102. Start po scaleniu poprzedników przez lidera.

## Zakres
Punkt odniesienia w game/Assets/_Project — `Gameplay/RefuelVolume.cs`. Poza listą zapisu tylko odczyt.
Udostępnij czystą kalkulację dla B-438. Zwróć zapłatę, koszt i wynik w PLN oraz jawny brak estymaty. Wykorzystaj zasady FuelQuote. Pokaż przypadek odwrócenia rankingu przez pusty dojazd i porównaj saldo przed i po.
D102 obowiązuje w całości. Jeden profil to jedna firma. Rozliczenia w PLN, stała cena paliwa z ustawień, nowe oferty po trzech opłaconych dostawach klienta, raport o północy symulacji. Parametry w danych.
Do zapisu poza własnym STATUS.md i dowodami
- `game/Assets/_Project/Gameplay/OfferMargin.cs`
- `game/Assets/_Project/Gameplay/OfferMargin.cs.meta`
- `game/Assets/_Project/Tests/EditMode/Wave19OfferMarginTests.cs`
- `game/Assets/_Project/Tests/EditMode/Wave19OfferMarginTests.cs.meta`

## Odbiór
Przy zadanym zużyciu i dystansie wraz z pustym dojazdem odejmij szacowany koszt paliwa od zapłaty. Brak danych zużycia ukrywa ranking. Porównanie nie księguje wydatku.

Przed Unity sprawdź blokadę PHONE_RUN i zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g19-marza-s25`. Uruchom `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`. W finally zwolnij slot przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner g19-marza-s25`. Dołącz XML i wyniki przypadków granicznych. Przy zmianach wizualnych wykonaj visual-qa przed i po na High w clear i overcast, obejrzyj PNG.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-424 w docs/owner/BACKLOG-S23.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem w pamięci, bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych scen i prefabów ani kasowania meta. Bez Google Maps, Street View, Earth i cudzych marek. Parametry prób oznacz WORKING_VALUE. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g19-marza-s25/WYNIKI.md. Bez push i scalania.
