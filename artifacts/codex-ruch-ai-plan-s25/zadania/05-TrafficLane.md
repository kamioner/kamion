# AI-05 — Pozycja na pasie

Wymagane wcześniej — 04. Obowiązuje docs/design/RUCH-AI.md i zasady repo. Wyłącznie scena generowana w pamięci, bez importu świata i zmian wspólnych plików. Brak zależności zgłoś liderowi.

Pliki pod game/Assets/_Project wraz z własnymi .meta
- Gameplay/Traffic/TrafficLane.cs
- Tests/PlayMode/TrafficLaneTests.cs

Przelicz s na punkt i styczną z przekrojem oraz kierunkowymi maskami.

## Odbiór PlayMode
Na prostej w obu kierunkach agent pozostaje po swojej stronie. Bez przekroju i liczby pasów brak spawnu.

Po zajęciu slotu heavy uruchom pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 i zwolnij slot po próbach. Dołącz XML oraz ślad TrafficLaneTests z ziarnem i wynikiem. Przy zmianie obrazu porównaj PNG High clear i overcast przed i po. STATUS.md i commit WIP po każdym kroku.
