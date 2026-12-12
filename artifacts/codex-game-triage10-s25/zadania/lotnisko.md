# B-055 · Pas lotniska na granicy scen

M (WORKING_VALUE) · Regresja po imporcie · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza 8fd142d30.
Status s25 „zrobione-czeka-na-redo”. Przed startem potwierdź u lidera wersję odświeżonego importu dla tej pozycji. Użyj gotowej sceny tylko do odczytu. Brak importu oznacza blokadę.

## Zakres

Dodaj próbę wspólnego załadowania Dojlid i Krywlany w obu kolejnościach. Z krywlany_runway i drogi porównaj styk pasa z trawą oraz widoczność hangarów.

Dostarcz wykonywalną regresję PlayMode. Błąd zawartości zgłoś liderowi z identyfikatorem obiektu.

## Pliki do zapisu

- `game/Assets/_Project/Tests/PlayMode/B055IntegrationTests.cs`
- `game/Assets/_Project/Tests/PlayMode/B055IntegrationTests.cs.meta`

## Odbiór

W obu kolejnościach brak szczeliny i podwójnego asfaltu. Oznakowanie 27 L oraz trzy bryły hangarów według B-055 pozostają na miejscu. Test wykrywa zdublowanie fragmentu na kopii.

Po sprawdzeniu PHONE_RUN zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner b055-lotnisko`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter B055IntegrationTests`. Jeden proces Unity na katalog, na pierwszym planie. Wykonaj visual-qa High clear i overcast przed i po, obejrzyj PNG. Zwolnij slot tą samą komendą z -Release zamiast -Acquire.

Pracuj na własnej gałęzi zgodnie z CLAUDE.md, AGENT-RULES i docs/06. Bez zmian kafli, generatorów, scen, prefabów, ProjectSettings, Packages i asmdef. Po każdym kroku commit WIP i własny STATUS.md z następną komendą. W artifacts/b055-lotnisko/WYNIKI.md podaj SHA, wersję danych, wynik przed i po, dowody oraz braki jako UNVERIFIED. Bez scalania i push.
