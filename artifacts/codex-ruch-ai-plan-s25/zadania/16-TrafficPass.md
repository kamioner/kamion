# AI-16 — Wyprzedzanie

Wymagane wcześniej — 12,15. Obowiązuje docs/design/RUCH-AI.md i zasady repo. Wyłącznie scena generowana w pamięci, bez importu świata i zmian wspólnych plików. Brak zależności zgłoś liderowi.

Pliki pod game/Assets/_Project wraz z własnymi .meta
- Gameplay/Traffic/TrafficPass.cs
- Tests/PlayMode/TrafficPassTests.cs

Zarezerwuj oba pasy, sygnalizuj i zweryfikuj powrót.

## Odbiór PlayMode
Na dwupasowej S8 osobowy mija zestaw i wraca z odstępem. Zajęcie luki przed startem anuluje manewr, na drodze z przeciwka brak próby.

Po zajęciu slotu heavy uruchom pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 i zwolnij slot po próbach. Dołącz XML oraz ślad TrafficPassTests z ziarnem i wynikiem. Przy zmianie obrazu porównaj PNG High clear i overcast przed i po. STATUS.md i commit WIP po każdym kroku.
