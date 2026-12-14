# AI-13 — Rondo

Wymagane wcześniej — 12. Obowiązuje docs/design/RUCH-AI.md i zasady repo. Wyłącznie scena generowana w pamięci, bez importu świata i zmian wspólnych plików. Brak zależności zgłoś liderowi.

Pliki pod game/Assets/_Project wraz z własnymi .meta
- Gameplay/Traffic/TrafficCircle.cs
- Tests/PlayMode/TrafficCircleTests.cs

Wybierz pas wjazdu, lukę i legalny zjazd z obwiedni.

## Odbiór PlayMode
Na rondzie z ustąpieniem pojazd na obwiedni przejeżdża pierwszy. Zablokowany zjazd nie powoduje cięcia pasa.

Po zajęciu slotu heavy uruchom pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 i zwolnij slot po próbach. Dołącz XML oraz ślad TrafficCircleTests z ziarnem i wynikiem. Przy zmianie obrazu porównaj PNG High clear i overcast przed i po. STATUS.md i commit WIP po każdym kroku.
