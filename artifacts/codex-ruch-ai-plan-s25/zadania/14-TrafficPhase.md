# AI-14 — Światła

Wymagane wcześniej — 12. Obowiązuje docs/design/RUCH-AI.md i zasady repo. Wyłącznie scena generowana w pamięci, bez importu świata i zmian wspólnych plików. Brak zależności zgłoś liderowi.

Pliki pod game/Assets/_Project wraz z własnymi .meta
- Gameplay/Traffic/TrafficPhase.cs
- Tests/PlayMode/TrafficPhaseTests.cs

Przypisz fazy do łączników i dodaj tryb awarii.

## Odbiór PlayMode
Na węźle czerwone zatrzymuje, zielone z zatorem nie wpuszcza. Awaria bez znaków blokuje wlot, pojazd wewnątrz kończy przejazd.

Po zajęciu slotu heavy uruchom pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 i zwolnij slot po próbach. Dołącz XML oraz ślad TrafficPhaseTests z ziarnem i wynikiem. Przy zmianie obrazu porównaj PNG High clear i overcast przed i po. STATUS.md i commit WIP po każdym kroku.
