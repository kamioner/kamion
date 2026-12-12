# B-052 · Linia drzew przy drodze na Krywlany

M (WORKING_VALUE) · Korekta po reprodukcji · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza 8fd142d30.
Status s25 „zrobione-czeka-na-redo”. Przed startem potwierdź u lidera wersję odświeżonego importu dla tej pozycji. Użyj gotowej sceny tylko do odczytu. Brak importu oznacza blokadę.

## Zakres

Odtwórz P11-056 w Dojlidach i przejazd przez granicę HLOD na Low. Ustal, czy odrywanie koron pojawia się dopiero po zmianie wariantu renderowania. Wyrównaj maskę sylwety między wariantami, zachowując culling.

Dodaj regresję PlayMode. Zmiany produkcyjne ogranicz do odtworzonego problemu. Jeśli próba przechodzi, zachowaj test i dowód bez strojenia parametrów.

## Pliki do zapisu

- `game/Assets/_Project/Rendering/Runtime/ForestFastPath.cs`
- `game/Assets/_Project/Rendering/Shaders/ForestCanopy.shader`
- `game/Assets/_Project/Tests/PlayMode/B052IntegrationTests.cs`
- `game/Assets/_Project/Tests/PlayMode/B052IntegrationTests.cs.meta`

## Odbiór

Pokaż sąsiednie klatki z obu kierunków. Brak prześwitu między pniami i koronami oraz nagłej pionowej krawędzi. Porównaj liczbę wywołań rysowania i p95 na tej samej trasie.

Po sprawdzeniu PHONE_RUN zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner b052-las`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter B052IntegrationTests`. Jeden proces Unity na katalog, na pierwszym planie. Wykonaj visual-qa High clear i overcast przed i po, obejrzyj PNG. Zwolnij slot tą samą komendą z -Release zamiast -Acquire.

Pracuj na własnej gałęzi zgodnie z CLAUDE.md, AGENT-RULES i docs/06. Bez zmian kafli, generatorów, scen, prefabów, ProjectSettings, Packages i asmdef. Po każdym kroku commit WIP i własny STATUS.md z następną komendą. W artifacts/b052-las/WYNIKI.md podaj SHA, wersję danych, wynik przed i po, dowody oraz braki jako UNVERIFIED. Bez scalania i push.
