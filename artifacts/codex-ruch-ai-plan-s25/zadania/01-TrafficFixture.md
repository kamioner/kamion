# AI-01 — Sceny próbne

Wymagane wcześniej — —. Obowiązuje docs/design/RUCH-AI.md i zasady repo. Wyłącznie scena generowana w pamięci, bez importu świata i zmian wspólnych plików. Brak zależności zgłoś liderowi.

Pliki pod game/Assets/_Project wraz z własnymi .meta
- Tests/PlayMode/TrafficFixture.cs
- Tests/PlayMode/TrafficFixtureTests.cs

Zbuduj w PlayMode prostą, węzeł, rondo, zatokę i parę kafli z RouteGraph w pamięci. Udostępnij zegar, seed i rejestr modułów.

## Odbiór PlayMode
Dwukrotnie utwórz i zamknij prostą. Identyczny graf i brak obiektów po zamknięciu.

Po zajęciu slotu heavy uruchom pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 i zwolnij slot po próbach. Dołącz XML oraz ślad TrafficFixtureTests z ziarnem i wynikiem. Przy zmianie obrazu porównaj PNG High clear i overcast przed i po. STATUS.md i commit WIP po każdym kroku.
