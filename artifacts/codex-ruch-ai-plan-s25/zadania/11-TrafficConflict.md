# AI-11 — Rezerwacja przejazdu

Wymagane wcześniej — 07,10. Obowiązuje docs/design/RUCH-AI.md i zasady repo. Wyłącznie scena generowana w pamięci, bez importu świata i zmian wspólnych plików. Brak zależności zgłoś liderowi.

Pliki pod game/Assets/_Project wraz z własnymi .meta
- Gameplay/Traffic/TrafficConflict.cs
- Tests/PlayMode/TrafficConflictTests.cs

Przydziel komplet stref i miejsce na wyjeździe atomowo.

## Odbiór PlayMode
Zablokuj wyjazd na krzyżówce. Nikt nie zajmuje środka. Po odblokowaniu drugi kolizyjny wlot czeka do wyjścia ogona.

Po zajęciu slotu heavy uruchom pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 i zwolnij slot po próbach. Dołącz XML oraz ślad TrafficConflictTests z ziarnem i wynikiem. Przy zmianie obrazu porównaj PNG High clear i overcast przed i po. STATUS.md i commit WIP po każdym kroku.
