# AI-03 — Profile i obrysy

Wymagane wcześniej — 02. Obowiązuje docs/design/RUCH-AI.md i zasady repo. Wyłącznie scena generowana w pamięci, bez importu świata i zmian wspólnych plików. Brak zależności zgłoś liderowi.

Pliki pod game/Assets/_Project wraz z własnymi .meta
- Gameplay/Traffic/TrafficProfiles.cs
- Tests/PlayMode/TrafficProfilesTests.cs

Zdefiniuj cztery profile z wymiarami, dynamiką i ograniczeniami dostępu.

## Odbiór PlayMode
Na łuku porównaj tor auta i zestawu. Ogon zestawu zajmuje wewnętrzny pas dłużej, brak wymiarów blokuje start.

Po zajęciu slotu heavy uruchom pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 i zwolnij slot po próbach. Dołącz XML oraz ślad TrafficProfilesTests z ziarnem i wynikiem. Przy zmianie obrazu porównaj PNG High clear i overcast przed i po. STATUS.md i commit WIP po każdym kroku.
