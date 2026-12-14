# AI-17 — Kontakt fizyczny

Wymagane wcześniej — 15. Obowiązuje docs/design/RUCH-AI.md i zasady repo. Wyłącznie scena generowana w pamięci, bez importu świata i zmian wspólnych plików. Brak zależności zgłoś liderowi.

Pliki pod game/Assets/_Project wraz z własnymi .meta
- Gameplay/Traffic/TrafficContact.cs
- Tests/PlayMode/TrafficContactTests.cs

Obsłuż pary kontaktowe i wznowienie po rozdzieleniu.

## Odbiór PlayMode
Na prostej wymuś kontakt z naczepą przez kilka kroków. Jedno zdarzenie, bez teleportacji. Po rozdzieleniu i nowym kontakcie kolejne zdarzenie.

Po zajęciu slotu heavy uruchom pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 i zwolnij slot po próbach. Dołącz XML oraz ślad TrafficContactTests z ziarnem i wynikiem. Przy zmianie obrazu porównaj PNG High clear i overcast przed i po. STATUS.md i commit WIP po każdym kroku.
