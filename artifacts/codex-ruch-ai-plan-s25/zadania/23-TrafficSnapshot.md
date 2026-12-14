# AI-23 — Zapis i migracja

Wymagane wcześniej — 13,14,16,18,22. Obowiązuje docs/design/RUCH-AI.md i zasady repo. Wyłącznie scena generowana w pamięci, bez importu świata i zmian wspólnych plików. Brak zależności zgłoś liderowi.

Pliki pod game/Assets/_Project wraz z własnymi .meta
- Gameplay/Traffic/TrafficSnapshot.cs
- Tests/PlayMode/TrafficSnapshotTests.cs

Dodaj kodek sekcji sesji w pamięci, walidację i odbudowę indeksów.

## Odbiór PlayMode
Zapisz w trakcie zmiany pasa i postoju PKS. Porównaj ślad po wznowieniu. Zmień rewizję i wczytaj starszy zapis, bez duplikatów i utraty gracza.

Po zajęciu slotu heavy uruchom pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 i zwolnij slot po próbach. Dołącz XML oraz ślad TrafficSnapshotTests z ziarnem i wynikiem. Przy zmianie obrazu porównaj PNG High clear i overcast przed i po. STATUS.md i commit WIP po każdym kroku.
