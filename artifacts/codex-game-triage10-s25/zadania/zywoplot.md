# B-019 · Żywopłoty przy domach

M (WORKING_VALUE) · Korekta po reprodukcji · [BACKLOG-S21](../../../docs/owner/BACKLOG-S21.md) · baza 8fd142d30.
Status s25 „zrobione-czeka-na-redo”. Przed startem potwierdź u lidera wersję odświeżonego importu dla tej pozycji. Użyj gotowej sceny tylko do odczytu. Brak importu oznacza blokadę.

## Zakres

Na froncie posesji w C porównaj bok i czoło strzyżonego żywopłotu oraz wariant niestrzyżony. Gdy import ma poprawne UV, usuń rozciąganie powstające przy próbkowaniu materiału żywopłotu.

Dodaj regresję PlayMode. Zmiany produkcyjne ogranicz do odtworzonego problemu. Jeśli próba przechodzi, zachowaj test i dowód bez strojenia parametrów.

## Pliki do zapisu

- `game/Assets/_Project/Rendering/Shaders/Vegetation.shader`
- `game/Assets/_Project/Tests/PlayMode/B019IntegrationTests.cs`
- `game/Assets/_Project/Tests/PlayMode/B019IntegrationTests.cs.meta`

## Odbiór

Pokaż zmianę skali wzoru na jednostkę długości obu ścian i przejazd wzdłuż płotu. Brak uskoku UV na rogu, identycznych sylwetek w całym rzędzie oraz zmian na drzewach kontrolnych.

Po sprawdzeniu PHONE_RUN zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner b019-zywoplot`. Uruchom `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter B019IntegrationTests`. Jeden proces Unity na katalog, na pierwszym planie. Wykonaj visual-qa High clear i overcast przed i po, obejrzyj PNG. Zwolnij slot tą samą komendą z -Release zamiast -Acquire.

Pracuj na własnej gałęzi zgodnie z CLAUDE.md, AGENT-RULES i docs/06. Bez zmian kafli, generatorów, scen, prefabów, ProjectSettings, Packages i asmdef. Po każdym kroku commit WIP i własny STATUS.md z następną komendą. W artifacts/b019-zywoplot/WYNIKI.md podaj SHA, wersję danych, wynik przed i po, dowody oraz braki jako UNVERIFIED. Bez scalania i push.
