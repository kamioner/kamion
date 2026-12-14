# AI-20 — Pula i widoczność

Wymagane wcześniej — 06,19. Obowiązuje docs/design/RUCH-AI.md i zasady repo. Wyłącznie scena generowana w pamięci, bez importu świata i zmian wspólnych plików. Brak zależności zgłoś liderowi.

Pliki pod game/Assets/_Project wraz z własnymi .meta
- Gameplay/Traffic/TrafficPool.cs
- Tests/PlayMode/TrafficPoolTests.cs

Wprowadź limity, recykling i przejście daleki–bliski.

## Odbiór PlayMode
Na prostej z lustrem odrzuć widoczny spawn. Przy pełnej puli licznik odmów rośnie, po zwrocie ciało nie dziedziczy prędkości.

Po zajęciu slotu heavy uruchom pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 i zwolnij slot po próbach. Dołącz XML oraz ślad TrafficPoolTests z ziarnem i wynikiem. Przy zmianie obrazu porównaj PNG High clear i overcast przed i po. STATUS.md i commit WIP po każdym kroku.
