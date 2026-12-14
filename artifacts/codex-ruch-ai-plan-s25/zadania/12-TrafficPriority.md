# AI-12 — Pierwszeństwo

Wymagane wcześniej — 11. Obowiązuje docs/design/RUCH-AI.md i zasady repo. Wyłącznie scena generowana w pamięci, bez importu świata i zmian wspólnych plików. Brak zależności zgłoś liderowi.

Pliki pod game/Assets/_Project wraz z własnymi .meta
- Gameplay/Traffic/TrafficPriority.cs
- Tests/PlayMode/TrafficPriorityTests.cs

Obsłuż znaki, prawą stronę, lewoskręt i remis cykliczny.

## Odbiór PlayMode
Na krzyżówce sprawdź ustąpienie prawemu, potem zamień priorytet znakiem. STOP wymusza postój. Przy symetrii kolumna w końcu rusza.

Po zajęciu slotu heavy uruchom pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 i zwolnij slot po próbach. Dołącz XML oraz ślad TrafficPriorityTests z ziarnem i wynikiem. Przy zmianie obrazu porównaj PNG High clear i overcast przed i po. STATUS.md i commit WIP po każdym kroku.
