# AI-19 — Popyt

Wymagane wcześniej — 09. Obowiązuje docs/design/RUCH-AI.md i zasady repo. Wyłącznie scena generowana w pamięci, bez importu świata i zmian wspólnych plików. Brak zależności zgłoś liderowi.

Pliki pod game/Assets/_Project wraz z własnymi .meta
- Gameplay/Traffic/TrafficDemand.cs
- Tests/PlayMode/TrafficDemandTests.cs

Dodaj akumulatory wlotów i fazy doby z tabeli, uwzględnij kursy.

## Odbiór PlayMode
Na pustych wlotach przez godzinę gry przy stałej fazie liczba prób odpowiada tabeli. Po blokadzie brak serii zaległych aut.

Po zajęciu slotu heavy uruchom pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 i zwolnij slot po próbach. Dołącz XML oraz ślad TrafficDemandTests z ziarnem i wynikiem. Przy zmianie obrazu porównaj PNG High clear i overcast przed i po. STATUS.md i commit WIP po każdym kroku.
