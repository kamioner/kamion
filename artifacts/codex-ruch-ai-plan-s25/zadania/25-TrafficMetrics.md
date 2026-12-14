# AI-25 — Koszt i odbiór

Wymagane wcześniej — 24. Obowiązuje docs/design/RUCH-AI.md i zasady repo. Wyłącznie scena generowana w pamięci, bez importu świata i zmian wspólnych plików. Brak zależności zgłoś liderowi.

Pliki pod game/Assets/_Project wraz z własnymi .meta
- Gameplay/Traffic/TrafficMetrics.cs
- Tests/PlayMode/TrafficMetricsTests.cs

Dodaj liczniki CPU, pamięci, odmów, GC i telemetryczny przełącznik A/B w scenie próbnej.

## Odbiór PlayMode
W playerze Windows porównaj pustą i obciążoną scenę narożnika z progami projektu. Załącz CSV, raport i ocenę par PNG. Przekroczenie lub brak pomiaru blokuje PASS.

Po zajęciu slotu heavy uruchom pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 i zwolnij slot po próbach. Dołącz XML oraz ślad TrafficMetricsTests z ziarnem i wynikiem. Przy zmianie obrazu porównaj PNG High clear i overcast przed i po. STATUS.md i commit WIP po każdym kroku.
