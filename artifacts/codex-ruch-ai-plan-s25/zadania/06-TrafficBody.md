# AI-06 — Dynamika bliska

Wymagane wcześniej — 05. Obowiązuje docs/design/RUCH-AI.md i zasady repo. Wyłącznie scena generowana w pamięci, bez importu świata i zmian wspólnych plików. Brak zależności zgłoś liderowi.

Pliki pod game/Assets/_Project wraz z własnymi .meta
- Gameplay/Traffic/TrafficBody.cs
- Tests/PlayMode/TrafficBodyTests.cs

Steruj ciałem siłami w stałym kroku, śledź oś pasa i obrys.

## Odbiór PlayMode
Na łuku zmień częstotliwość renderu przy stałym kroku. Auto pozostaje w korytarzu i zatrzymuje się przed przeszkodą przy zadanym zapasie.

Po zajęciu slotu heavy uruchom pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 i zwolnij slot po próbach. Dołącz XML oraz ślad TrafficBodyTests z ziarnem i wynikiem. Przy zmianie obrazu porównaj PNG High clear i overcast przed i po. STATUS.md i commit WIP po każdym kroku.
