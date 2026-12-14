# AI-04 — Trasa po grafie

Wymagane wcześniej — 03. Obowiązuje docs/design/RUCH-AI.md i zasady repo. Wyłącznie scena generowana w pamięci, bez importu świata i zmian wspólnych plików. Brak zależności zgłoś liderowi.

Pliki pod game/Assets/_Project wraz z własnymi .meta
- Gameplay/Traffic/TrafficRoute.cs
- Tests/PlayMode/TrafficRouteTests.cs

Czytaj skierowane wyjścia, zakazy skrętów i limity pojazdu z RouteGraph.

## Odbiór PlayMode
Na rozwidleniu z no-truck osobowy wybiera skrót, ciężarowy objazd. Po zamknięciu objazdu brak trasy, bez jazdy pod prąd.

Po zajęciu slotu heavy uruchom pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 i zwolnij slot po próbach. Dołącz XML oraz ślad TrafficRouteTests z ziarnem i wynikiem. Przy zmianie obrazu porównaj PNG High clear i overcast przed i po. STATUS.md i commit WIP po każdym kroku.
