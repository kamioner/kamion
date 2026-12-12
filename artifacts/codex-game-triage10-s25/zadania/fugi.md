# B-043 · Szyby i fugi hali przy Kuronia

S (WORKING_VALUE) · Regresja po imporcie · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza 8fd142d30.
Status s25 „zrobione-czeka-na-redo”. Przed startem potwierdź u lidera wersję odświeżonego importu dla tej pozycji. Użyj gotowej sceny tylko do odczytu. Brak importu oznacza blokadę.

## Zakres

Dodaj próbę przełączenia LOD zachodniego szczytu K3 w Dojlidach 5_1 i 5_2. Porównaj podziały okien z P11-001 oraz kierunek fug w URP.

Dostarcz wykonywalną regresję PlayMode. Błąd zawartości zgłoś liderowi z identyfikatorem obiektu.

## Pliki do zapisu

- `game/Assets/_Project/Tests/PlayMode/B043IntegrationTests.cs`
- `game/Assets/_Project/Tests/PlayMode/B043IntegrationTests.cs.meta`

## Odbiór

W obu wariantach widać dwa pasma po cztery pola i pięć pól pionu klatki wg B-043. Test wychwytuje brak pola na kopii. Pokaż klatki przed i po przełączeniu.

Po sprawdzeniu PHONE_RUN zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner b043-fugi`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter B043IntegrationTests`. Jeden proces Unity na katalog, na pierwszym planie. Wykonaj visual-qa High clear i overcast przed i po, obejrzyj PNG. Zwolnij slot tą samą komendą z -Release zamiast -Acquire.

Pracuj na własnej gałęzi zgodnie z CLAUDE.md, AGENT-RULES i docs/06. Bez zmian kafli, generatorów, scen, prefabów, ProjectSettings, Packages i asmdef. Po każdym kroku commit WIP i własny STATUS.md z następną komendą. W artifacts/b043-fugi/WYNIKI.md podaj SHA, wersję danych, wynik przed i po, dowody oraz braki jako UNVERIFIED. Bez scalania i push.
