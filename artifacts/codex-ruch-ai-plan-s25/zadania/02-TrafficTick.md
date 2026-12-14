# AI-02 — Krok i tożsamość

Wymagane wcześniej — 01. Obowiązuje docs/design/RUCH-AI.md i zasady repo. Wyłącznie scena generowana w pamięci, bez importu świata i zmian wspólnych plików. Brak zależności zgłoś liderowi.

Pliki pod game/Assets/_Project wraz z własnymi .meta
- Gameplay/Traffic/TrafficTick.cs
- Tests/PlayMode/TrafficTickTests.cs

Dodaj migawkę, fazy wniosków i zatwierdzenia oraz stabilne ID.

## Odbiór PlayMode
Na prostej odwróć kolejność rejestracji przy tych samych ID. Ślad decyzji identyczny, pauza nie przesuwa s.

Po zajęciu slotu heavy uruchom pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 i zwolnij slot po próbach. Dołącz XML oraz ślad TrafficTickTests z ziarnem i wynikiem. Przy zmianie obrazu porównaj PNG High clear i overcast przed i po. STATUS.md i commit WIP po każdym kroku.
