# AI-22 — Wyładowanie

Wymagane wcześniej — 08,17,21. Obowiązuje docs/design/RUCH-AI.md i zasady repo. Wyłącznie scena generowana w pamięci, bez importu świata i zmian wspólnych plików. Brak zależności zgłoś liderowi.

Pliki pod game/Assets/_Project wraz z własnymi .meta
- Gameplay/Traffic/TrafficRetire.cs
- Tests/PlayMode/TrafficRetireTests.cs

Odłącz dane kafla, wyczyść rezerwacje i odfiltruj stare zdarzenia.

## Odbiór PlayMode
Wyładuj sąsiada podczas wjazdu do zatoki. Brak wiszącej rezerwacji i zniknięcia widocznego ciała. Stary callback nie usuwa nowej generacji.

Po zajęciu slotu heavy uruchom pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 i zwolnij slot po próbach. Dołącz XML oraz ślad TrafficRetireTests z ziarnem i wynikiem. Przy zmianie obrazu porównaj PNG High clear i overcast przed i po. STATUS.md i commit WIP po każdym kroku.
