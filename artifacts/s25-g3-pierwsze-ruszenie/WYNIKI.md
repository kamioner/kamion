# B-218 · Pierwsza jazda na placu · ODBIOR-12 pkt 2
**Player #12 — UNVERIFIED.** Przed i po kontroli offline wykonano 0/12 obserwacji. Brak podstaw do PASS lub FAIL jazdy. Bez zmian gry.
Gałąź codex-g3-pierwsze-ruszenie-s25, baza 092d75bec63f9fb220541c5949dbab42acc19908. Sprawdzono źródła paczki c4ba86cd503d56714b0a32bb89a932fdbe97298d.
W worktree brak Kamion.exe, build-id.json i Tractor4x2_TRAKT.prefab. Wspólny artifacts/build12-s25/package-build12-dry-run.txt podaje 326a5ef9fd32 wyłącznie dla próby pakowania. Nie potwierdzono tożsamości playera. Windows.Gaming.Input.Gamepad zwrócił 0 urządzeń. Unity i VQA nie uruchamiano.
**Instrukcja §2.1 — PASS offline** dla przypisań i komend. DrivingActionCatalog.cs 53–54, 70–72, 77, 80 oraz DrivingLabBootstrap.cs 727–729, 900–908, 957–965 potwierdzają sterowanie, start w automatycznym D z postojowym bez automatyzacji i niezależne N oraz przełączenie postojowego. HudModel.cs (HudWarnings) przewiduje czerwony POSTOJOWY. Widoczność i fizyka wymagają pomiaru.
Poniżej plan obu prób. W każdej kolumnie wyniku U oznacza UNVERIFIED dla wejścia, biegu, postojowego i reakcji. D oznacza pozycję selektora.

|Krok|Klawiatura|Pad|Oczekiwany bieg / postojowy / reakcja|Klawiatura wynik|Pad wynik|
|---|---|---|---|---|---|
|1|Bez wejścia|Puść spusty i gałki|D / włączony / czerwony POSTOJOWY, 0 km/h, stoi|U|U|
|2|Trzymaj S, raz Spacja|Trzymaj lewy spust, raz dolny|D / wyłączony / kontrolka gaśnie, stoi na roboczym|U|U|
|3|Puść S, krótko W|Puść lewy, lekko prawy spust|D / wyłączony / do przodu, ponad 0 km/h|U|U|
|4|Krótko A i puść|Lewa gałka lekko w lewo i puść|D / wyłączony / łuk w lewo, naczepa podąża bez kontaktu|U|U|
|5|Puść gaz, trzymaj S|Puść prawy, trzymaj lewy spust|D / wyłączony / 0 km/h, brak ruchu względem linii|U|U|
|6|Trzymaj S, 2, raz Spacja, puść S|Trzymaj lewy spust, prawy przycisk, raz dolny, puść spust|N / włączony / POSTOJOWY, bez toczenia|U|U|

**Budżety GIS — PASS.** wgpy.cmd -m pytest -q -p no:cacheprovider dla test_budget_0221.py, test_typology_0238.py, test_world_v31.py i test_hero_bridge.py w tests/gis dał 77 PASS w 74,92 s.
**Lider:** w rozpakowanej #12 sprawdź gitSha i contentHash w build-id.json, uruchom Kamion-okno.cmd. Plac testowy, sprzęgnięta naczepa, wolny plac, panele zamknięte, domyślne przypisania. Najpierw klawiatura, potem przez menu świeży start tego samego zestawu z padem. Wymagane 12 OK bez dodatkowych komend. Przy błędzie zachowaj zrzut i uruchom Zbierz-logi.cmd przed restartem.
