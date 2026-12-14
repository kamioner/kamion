# AI-10 — Łączniki pasów

Wymagane wcześniej — 05. Obowiązuje docs/design/RUCH-AI.md i zasady repo. Wyłącznie scena generowana w pamięci, bez importu świata i zmian wspólnych plików. Brak zależności zgłoś liderowi.

Pliki pod game/Assets/_Project wraz z własnymi .meta
- Gameplay/Traffic/TrafficConnector.cs
- Tests/PlayMode/TrafficConnectorTests.cs

Wyprowadź dozwolone skręty i przecięcia obrysów według poziomu.

## Odbiór PlayMode
Na węźle pas tylko w lewo nie prowadzi prosto. Przejazd górą nie tworzy konfliktu z dołem.

Po zajęciu slotu heavy uruchom pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 i zwolnij slot po próbach. Dołącz XML oraz ślad TrafficConnectorTests z ziarnem i wynikiem. Przy zmianie obrazu porównaj PNG High clear i overcast przed i po. STATUS.md i commit WIP po każdym kroku.
