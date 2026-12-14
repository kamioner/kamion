# AI-21 — Szew grafu

Wymagane wcześniej — 10,20. Obowiązuje docs/design/RUCH-AI.md i zasady repo. Wyłącznie scena generowana w pamięci, bez importu świata i zmian wspólnych plików. Brak zależności zgłoś liderowi.

Pliki pod game/Assets/_Project wraz z własnymi .meta
- Gameplay/Traffic/TrafficPortal.cs
- Tests/PlayMode/TrafficPortalTests.cs

Paruj portale i przekazuj stan z nadmiarem s oraz zajętością ogona.

## Odbiór PlayMode
Na parze kafli przejedź szew przy zmianie początku świata. Jedno ID, ciągłość s po odjęciu długości krawędzi. Dwa dopasowania zamykają portal.

Po zajęciu slotu heavy uruchom pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 i zwolnij slot po próbach. Dołącz XML oraz ślad TrafficPortalTests z ziarnem i wynikiem. Przy zmianie obrazu porównaj PNG High clear i overcast przed i po. STATUS.md i commit WIP po każdym kroku.
