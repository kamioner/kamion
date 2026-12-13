# B-026 · Zieleń tablic z miejsca kierowcy

S (WORKING_VALUE) · Korekta po reprodukcji · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza 8fd142d30.
Status s25 „zrobione-czeka-na-redo”. Przed startem potwierdź u lidera wersję odświeżonego importu dla tej pozycji. Użyj gotowej sceny tylko do odczytu. Brak importu oznacza blokadę.

## Zakres

Na odświeżonej bibliotece z ADR 0236 porównaj lico tablicy przed i po próbkowaniu tekstury. Usuń ewentualną podwójną konwersję barw wyłącznie w ścieżce lica.

Dodaj regresję PlayMode. Zmiany produkcyjne ogranicz do odtworzonego problemu. Jeśli próba przechodzi, zachowaj test i dowód bez strojenia parametrów.

## Pliki do zapisu

- `game/Assets/_Project/Rendering/Shaders/FurnitureSign.shader`
- `game/Assets/_Project/Tests/PlayMode/B026IntegrationTests.cs`
- `game/Assets/_Project/Tests/PlayMode/B026IntegrationTests.cs.meta`

## Odbiór

Wejście sRGB (0,120,90) wg B-026 przechodzi pojedynczą konwersję. Oddziel wartość materiału od wyniku po oświetleniu. Porównaj biel liter i zielone tło w dzień oraz przy światłach nocą.

Po sprawdzeniu PHONE_RUN zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner b026-drogowskaz`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter B026IntegrationTests`. Jeden proces Unity na katalog, na pierwszym planie. Wykonaj visual-qa High clear i overcast przed i po, obejrzyj PNG. Zwolnij slot tą samą komendą z -Release zamiast -Acquire.

Pracuj na własnej gałęzi zgodnie z CLAUDE.md, AGENT-RULES i docs/06. Bez zmian kafli, generatorów, scen, prefabów, ProjectSettings, Packages i asmdef. Po każdym kroku commit WIP i własny STATUS.md z następną komendą. W artifacts/b026-drogowskaz/WYNIKI.md podaj SHA, wersję danych, wynik przed i po, dowody oraz braki jako UNVERIFIED. Bez scalania i push.
