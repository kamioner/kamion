# B-010 · Podpory młodych drzew na alei

S (WORKING_VALUE) · Korekta po reprodukcji · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza 8fd142d30.
Status s25 „zrobione-czeka-na-redo”. Przed startem potwierdź u lidera wersję odświeżonego importu dla tej pozycji. Użyj gotowej sceny tylko do odczytu. Brak importu oznacza blokadę.

## Zakres

Porównaj widoczność młodych drzew i palików na al. Tysiąclecia w C z drzewami przy Andersa. Jeżeli profil rozdziela powiązane elementy, uzgodnij ich odległość zanikania bez globalnego podnoszenia zasięgu.

Dodaj regresję PlayMode. Zmiany produkcyjne ogranicz do odtworzonego problemu. Jeśli próba przechodzi, zachowaj test i dowód bez strojenia parametrów.

## Pliki do zapisu

- `game/Assets/_Project/World/Runtime/WorldPropTierPolicy.cs`
- `game/Assets/_Project/Tests/PlayMode/B010IntegrationTests.cs`
- `game/Assets/_Project/Tests/PlayMode/B010IntegrationTests.cs.meta`

## Odbiór

Na dojeździe i odjeździe nie zostają samotne podpory ani ich cienie. Podaj odstępy z importu i liczbę widocznych obiektów na Low i High. Zachowaj istniejący rozstaw.

Po sprawdzeniu PHONE_RUN zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner b010-aleja`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter B010IntegrationTests`. Jeden proces Unity na katalog, na pierwszym planie. Wykonaj visual-qa High clear i overcast przed i po, obejrzyj PNG. Zwolnij slot tą samą komendą z -Release zamiast -Acquire.

Pracuj na własnej gałęzi zgodnie z CLAUDE.md, AGENT-RULES i docs/06. Bez zmian kafli, generatorów, scen, prefabów, ProjectSettings, Packages i asmdef. Po każdym kroku commit WIP i własny STATUS.md z następną komendą. W artifacts/b010-aleja/WYNIKI.md podaj SHA, wersję danych, wynik przed i po, dowody oraz braki jako UNVERIFIED. Bez scalania i push.
