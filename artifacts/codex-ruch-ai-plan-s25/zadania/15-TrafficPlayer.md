# AI-15 — Obrys gracza

Wymagane wcześniej — 07,11. Obowiązuje docs/design/RUCH-AI.md i zasady repo. Wyłącznie scena generowana w pamięci, bez importu świata i zmian wspólnych plików. Brak zależności zgłoś liderowi.

Pliki pod game/Assets/_Project wraz z własnymi .meta
- Gameplay/Traffic/TrafficPlayer.cs
- Tests/PlayMode/TrafficPlayerTests.cs

Wprowadź dwa człony zestawu jako przeszkody także przy cofaniu.

## Odbiór PlayMode
Na zakręcie ciągnik opuszcza pas przed naczepą. AI czeka do zejścia naczepy i hamuje po jej cofnięciu.

Po zajęciu slotu heavy uruchom pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 i zwolnij slot po próbach. Dołącz XML oraz ślad TrafficPlayerTests z ziarnem i wynikiem. Przy zmianie obrazu porównaj PNG High clear i overcast przed i po. STATUS.md i commit WIP po każdym kroku.
