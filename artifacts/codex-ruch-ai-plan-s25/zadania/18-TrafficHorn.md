# AI-18 — Klakson

Wymagane wcześniej — 17. Obowiązuje docs/design/RUCH-AI.md i zasady repo. Wyłącznie scena generowana w pamięci, bez importu świata i zmian wspólnych plików. Brak zależności zgłoś liderowi.

Pliki pod game/Assets/_Project wraz z własnymi .meta
- Gameplay/Traffic/TrafficHorn.cs
- Tests/PlayMode/TrafficHornTests.cs

Podłącz zdarzenie gracza i ogranicz powtarzanie ostrzeżeń AI.

## Odbiór PlayMode
Przy zatoce długi klakson gracza nie odbiera rezerwacji. Jedno ciągłe zagrożenie daje najwyżej jedno ostrzeżenie, nowe po wyciszeniu ponownie działa.

Po zajęciu slotu heavy uruchom pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 i zwolnij slot po próbach. Dołącz XML oraz ślad TrafficHornTests z ziarnem i wynikiem. Przy zmianie obrazu porównaj PNG High clear i overcast przed i po. STATUS.md i commit WIP po każdym kroku.
