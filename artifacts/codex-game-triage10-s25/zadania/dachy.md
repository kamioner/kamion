# B-011 · Dachy domów przy trasie

M (WORKING_VALUE) · Korekta po reprodukcji · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza 8fd142d30.
Status s25 „zrobione-czeka-na-redo”. Przed startem potwierdź u lidera wersję odświeżonego importu dla tej pozycji. Użyj gotowej sceny tylko do odczytu. Brak importu oznacza blokadę.

## Zakres

W C i Knyszynie dobierz dom z dachem skośnym i płaski obiekt kontrolny. Porównaj połacie źródłowe z siatką po scaleniu. Napraw wykazaną utratę trójkątów lub normalnych podczas importu.

Dodaj regresję PlayMode. Zmiany produkcyjne ogranicz do odtworzonego problemu. Jeśli próba przechodzi, zachowaj test i dowód bez strojenia parametrów.

## Pliki do zapisu

- `game/Assets/_Project/World/Import/WorldMeshBake.cs`
- `game/Assets/_Project/Tests/PlayMode/B011IntegrationTests.cs`
- `game/Assets/_Project/Tests/PlayMode/B011IntegrationTests.cs.meta`

## Odbiór

Podaj liczbę połaci i wysokość kalenicy przed scaleniem i po nim. Brak otwartej bryły i znikania dachu przy zmianie kąta kamery. Płaski dach bez zmian.

Po sprawdzeniu PHONE_RUN zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner b011-dachy`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter B011IntegrationTests`. Jeden proces Unity na katalog, na pierwszym planie. Wykonaj visual-qa High clear i overcast przed i po, obejrzyj PNG. Zwolnij slot tą samą komendą z -Release zamiast -Acquire.

Pracuj na własnej gałęzi zgodnie z CLAUDE.md, AGENT-RULES i docs/06. Bez zmian kafli, generatorów, scen, prefabów, ProjectSettings, Packages i asmdef. Po każdym kroku commit WIP i własny STATUS.md z następną komendą. W artifacts/b011-dachy/WYNIKI.md podaj SHA, wersję danych, wynik przed i po, dowody oraz braki jako UNVERIFIED. Bez scalania i push.
