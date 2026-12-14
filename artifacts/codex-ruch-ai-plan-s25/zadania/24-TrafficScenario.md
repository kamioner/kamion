# AI-24 — Próba łączna

Wymagane wcześniej — 23. Obowiązuje docs/design/RUCH-AI.md i zasady repo. Wyłącznie scena generowana w pamięci, bez importu świata i zmian wspólnych plików. Brak zależności zgłoś liderowi.

Pliki pod game/Assets/_Project wraz z własnymi .meta
- Gameplay/Traffic/TrafficScenario.cs
- Tests/PlayMode/TrafficScenarioTests.cs

Złóż moduły w scenie testowej i zbierz ślad decyzji oraz zajętości.

## Odbiór PlayMode
Przejedź od zatoru przez rondo do zatoki za szwem. Po powtórce z tym samym ziarnem te same przydziały i brak martwych rezerwacji.

Po zajęciu slotu heavy uruchom pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 i zwolnij slot po próbach. Dołącz XML oraz ślad TrafficScenarioTests z ziarnem i wynikiem. Przy zmianie obrazu porównaj PNG High clear i overcast przed i po. STATUS.md i commit WIP po każdym kroku.
