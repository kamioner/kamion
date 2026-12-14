# AI-08 — Adapter B-335

Wymagane wcześniej — 07 + B-309 + B-335. Obowiązuje docs/design/RUCH-AI.md i zasady repo. Wyłącznie scena generowana w pamięci, bez importu świata i zmian wspólnych plików. Brak zależności zgłoś liderowi.

Pliki pod game/Assets/_Project wraz z własnymi .meta
- Gameplay/Traffic/TrafficBay.cs
- Tests/PlayMode/TrafficBayTests.cs

Połącz TruckBayFit i BayQueue, obsłuż anulowanie i wyjazd.

## Odbiór PlayMode
Przy zatoce odrzuć za krótki obrys miejsca. Dwóch chętnych na dokładne minimum daje jednego właściciela, drugi jedzie dalej. Wyjazd zwalnia miejsce.

Po zajęciu slotu heavy uruchom pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 i zwolnij slot po próbach. Dołącz XML oraz ślad TrafficBayTests z ziarnem i wynikiem. Przy zmianie obrazu porównaj PNG High clear i overcast przed i po. STATUS.md i commit WIP po każdym kroku.
