# AI-09 — Linia regionalna

Wymagane wcześniej — 08. Obowiązuje docs/design/RUCH-AI.md i zasady repo. Wyłącznie scena generowana w pamięci, bez importu świata i zmian wspólnych plików. Brak zależności zgłoś liderowi.

Pliki pod game/Assets/_Project wraz z własnymi .meta
- Gameplay/Traffic/TrafficBus.cs
- Tests/PlayMode/TrafficBusTests.cs

Powiąż przystanki z trasą, zegarem postoju i rezerwacją zatoki.

## Odbiór PlayMode
Na pętli PKS obsługuje wolny przystanek, przy zajętym jedzie dalej i rejestruje pominięcie. Powrót czeka na lukę.

Po zajęciu slotu heavy uruchom pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 i zwolnij slot po próbach. Dołącz XML oraz ślad TrafficBusTests z ziarnem i wynikiem. Przy zmianie obrazu porównaj PNG High clear i overcast przed i po. STATUS.md i commit WIP po każdym kroku.
