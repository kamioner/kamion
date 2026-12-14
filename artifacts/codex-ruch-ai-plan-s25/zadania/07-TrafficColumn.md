# AI-07 — Adapter B-334

Wymagane wcześniej — 06 + B-334. Obowiązuje docs/design/RUCH-AI.md i zasady repo. Wyłącznie scena generowana w pamięci, bez importu świata i zmian wspólnych plików. Brak zależności zgłoś liderowi.

Pliki pod game/Assets/_Project wraz z własnymi .meta
- Gameplay/Traffic/TrafficColumn.cs
- Tests/PlayMode/TrafficColumnTests.cs

Podepnij FollowingController do indeksu obrysów, loguj lidera i wolny odstęp.

## Odbiór PlayMode
Na prostej zatrzymaj i uruchom lidera bez gracza. Brak przecięć i zamiany kolejności, ogon rusza. Powtórz na łuku.

Po zajęciu slotu heavy uruchom pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 i zwolnij slot po próbach. Dołącz XML oraz ślad TrafficColumnTests z ziarnem i wynikiem. Przy zmianie obrazu porównaj PNG High clear i overcast przed i po. STATUS.md i commit WIP po każdym kroku.
