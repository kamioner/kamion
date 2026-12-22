# Fala 126 · codex-game-triage126-s25 · S121

Wynik: przygotowano i zlecono 15 kart **B-10201–10215** (`Archery*`). Na gałęzi ostatni backlog to `S115` (B-9601–9615), w całości zarezerwowany. W równoległych falach: `triage121` = S116 / B-9701–9715 (`TableTennis*`), `triage122` = S117 / B-9801–9815 (`Volleyball*`), `triage123` = S118 / B-9901–9915 (`Floorball*`). Przedziały `B-10001–10015` (S119) i `B-10101–10115` (S120) pozostawiono wolne dla `triage124` i `triage125` (brak `cli.status` i brak rezerwacji w momencie startu). Zaproponowałem **S121** dla fikcyjnego turnieju łuczniczego na Podlasiu. Przed pisaniem kart zarezerwowałem `B-10201–10215` w `artifacts/lead-s25/backlog-reserved.txt`.

Gałąź `codex-game-triage126-s25`. Main w chwili startu: `00ebd64dd0`. Commit `BACKLOG-S121.md`: `795150fddc`. D107: bez Unity. D102 wpisane w S121 i w każdą kartę.

## Liczby przed / po

| Metryka | przed | po |
|---|---|---|
| Rezerwacje B-10201–10215 w `backlog-reserved.txt` | 0 | 15 |
| Karty w `zadania/` | 0 | 15 |
| Unikalne ścieżki zapisu w `sciezki.txt` | 0 | 60 |
| Istniejące pliki docelowe w worktree | 0 | 0 |
| Trafienia `Archery*` / `B102xx` w `Gameplay` i `EditMode` | 0 | 0 |
| Kolizje w `sciezki.txt` innych fal `triage*` | — | 0 |
| Kolizje w innych `artifacts/*/zadania/*.md` (UI, ruch AI, KTL, kierownice, inne fale) | — | 0 |
| Pliki `artifacts/codex-g126-b102NN-s25/task.md` | 0 | 15 |
| Wpisy `codex-g126-*` w `queue.txt` (każdy dokładnie raz) | 0 | 15 |
| GIS `--collect-only` | — | 77 tests collected (2,02 s) |
| GIS podzbiory uruchomione (`wgpy.cmd`) | — | 57/77 passed, 0 failed (20 deselected — UNVERIFIED) |

## Kolejność i zależności

Kolejka rosnąco `B-10201`…`B-10215`. Wszystkie 15 kart może wystartować równolegle: każda przyjmuje własne dane scenariusza, a jedyną zależnością projektową poza biblioteką standardową jest odczyt `game/Assets/_Project/Gameplay/CargoFit.cs`. Brak zależności między kartami tej fali.

- `B-10201`–`B-10208`: kompletacja i załadunek (`ArcheryArrowSpine`, `ArcheryBowstringPairs`, `ArcheryTargetButtCut`, `ArcheryFaceLotOrder`, `ArcheryStandSpan`, `ArcheryQuiverPeak`, `ArcheryGuardSlots`, `ArcheryBackstopLift`).
- `B-10209`–`B-10212`: rampa, otwarcie osi, dostęp do palet od tyłu i objazd po zapasowe strzały (`ArcheryRangeDock`, `ArcheryLaneRelease`, `ArcheryRearUnload`, `ArcherySpareArrows`).
- `B-10213`–`B-10215`: piecza nad sygnalizatorami, kaucje za łuki klubowe i raport doby (`ArcheryTimerCustody`, `ArcheryBowBond`, `ArcheryMidnightLedger`).

Zasady D102 wpisane w S121 i wszystkie 15 kart: PLN, stała cena paliwa z ustawień, stały klient po 3 udanych opłaconych dostawach, 1 profil = 1 firma, raport dnia o północy symulacji (płatność dokładnie o północy w `B-10215` trafia do kolejnej doby).

## Zmienione pliki

W gałęzi `codex-game-triage126-s25`:
- `docs/owner/BACKLOG-S121.md`
- `STATUS.md`
- `artifacts/codex-game-triage126-s25/{zadania/*.md,sciezki.txt,gis.log,WYNIKI.md}`

Poza gałęzią (zgodnie ze zleceniem):
- `C:\Users\matma\Documents\Claude\kamion\artifacts\lead-s25\backlog-reserved.txt` (+15 linii `B-10201`…`B-10215 codex-game-triage126-s25`)
- `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-g126-b10201-s25\task.md` … `codex-g126-b10215-s25\task.md` (15 plików)
- `C:\Users\matma\Documents\Claude\kamion\artifacts\lead-s25\queue.txt` (+15 nazw `codex-g126-b10201-s25`…`b10215-s25`)
- Kopia dowodów: `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-game-triage126-s25\`

## Czego nie zrobiłem / otwarte

- Zgodnie z instrukcją pracy równoległej (`Lider 17.12 09:45`) **nie tworzyłem kolejnego planisty** (`triage127`) i **nie powtarzałem odbioru** `codex-odbior-g51-g53-s25`.
- Nie uruchamiałem Unity ani `build_world` (tylko dokumenty, D107). Implementacja modeli i testy EditMode: `UNVERIFIED` do wykonania kart i zbiorczego odbioru z XML.
- Testy GIS budżetowe uruchomione częściowo (**57/77 passed, 0 failed**); 20 cięższych testów (`frame_budget`, `osowiec`, `suprasl`, `biezenstwa`, `house_roof`, `forest_bakes`, `lod1_wall`, `region`, `triangle_budget`, `authored`, `float_noise`) oznaczono jako `UNVERIFIED` ze względu na limit `WaitMsBeforeAsync=10 s` i zakaz uruchamiania długich zadań w tle w Antigravity/Neon.
- Bez zmian wizualnych i PNG (zadanie wyłącznie dokumentacyjne).

## Dowody

- `docs/owner/BACKLOG-S121.md`
- `artifacts/codex-game-triage126-s25/zadania/` (15 kart)
- `artifacts/codex-game-triage126-s25/sciezki.txt` (60 rozłącznych ścieżek)
- `artifacts/codex-game-triage126-s25/gis.log` (`57/77 passed, 0 failed, 20 deselected UNVERIFIED`)
- Kopia: `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-game-triage126-s25\`

## Następny krok dla lidera

Po scaleniu `codex-game-triage126-s25` i zakończeniu kart `codex-g126-b10201-s25`…`b10215-s25` sprawdzić cztery pliki każdej karty na badanym SHA oraz uruchomić pełny zestaw GIS (`C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`) i zbiorczy odbiór EditMode D107.

---

# Runda 2 (2026-12-19 ~20:30) · S122 · fala 127 · B-10301–10315

Wynik: poprzednia runda tego planisty (S121, B-10201–10215) była już scalona (`573051c10a`), a S121 w całości zarezerwowany — backlog wyczerpany. Zgodnie z trybem samodzielnym zaproponowałem nowy backlog **S122** („Jarmark bożonarodzeniowy na Podlasiu”, `docs/owner/BACKLOG-S122.md`, 15 pozycji B-10301–10315, modele `Market*`) i przygotowałem 15 kart gotowych do uruchomienia. Przedziały B-10001–10015 (S119) i B-10101–10115 (S120) zostały wolne dla triage124/125 (worktree na D:, bez rezerwacji w pliku). Wolne numery od B-10301 — przed pisaniem kart dopisałem `B-10301`…`B-10315` do `artifacts/lead-s25/backlog-reserved.txt` (każdy dokładnie raz, blok CRLF jak poprzednie fale).

Gałąź `codex-game-triage126-s25`. D107: bez Unity. D102 wpisane w S122 i w każdą kartę.

## Liczby przed / po

| Metryka | przed | po |
|---|---|---|
| Rezerwacje B-10301–10315 w `backlog-reserved.txt` | 0 | 15 |
| Karty `codex-g126-b103NN-s25.md` w `zadania/` | 0 | 15 |
| Unikalne ścieżki zapisu w `sciezki.txt` | 60 | 120 |
| Istniejące pliki docelowe w worktree (60 nowych ścieżek) | 0 | 0 |
| Trafienia `Market*` / `B103xx` w `Gameplay` i `EditMode` | 0 | 0 |
| Duplikaty linii w `sciezki.txt` / `backlog-reserved.txt` | — | 0 |
| Pliki `artifacts/codex-g126-b103NN-s25/task.md` | 0 | 15 |
| Wpisy `codex-g126-b103NN-s25` w `queue.txt` | 0 | 15 (łącznie 17 linii) |
| GIS `--collect-only` (4 pliki budżetowe) | — | 77 tests collected (1,76 s) |
| GIS podzbiory uruchomione (`wgpy.cmd`) | — | 57/77 passed, 0 failed (20 deselected — UNVERIFIED) |

## Kolejność i zależności

Kolejka rosnąco `B-10301`…`B-10315`. Wszystkie 15 kart może wystartować równolegle: każda przyjmuje własne dane scenariusza, a jedyną zależnością projektową poza biblioteką standardową jest odczyt `game/Assets/_Project/Gameplay/CargoFit.cs`. Brak zależności między kartami tej fali; ścieżki zapisu rozłączne (każda karta: własny `Gameplay/Market*.cs` + `.meta` + `Tests/EditMode/B103NNTests.cs` + `.meta`).

- `B-10301`–`B-10308`: kompletacja i załadunek (`MarketTreeHeight`, `MarketGarlandPairs`, `MarketCanopyCuts`, `MarketFlagLotOrder`, `MarketHeaterStandSpan`, `MarketMugPeak`, `MarketToolCrateSlots`, `MarketLiftBatches`).
- `B-10309`–`B-10312`: rampa, otwarcie stoiska, dostęp od tyłu i objazd po zapasowe choinki (`MarketDockSlot`, `MarketStallRelease`, `MarketRearUnload`, `MarketSpareTrees`).
- `B-10313`–`B-10315`: piecza nad grzałkami, kaucje za stoiska i raport doby (`MarketHeaterCustody`, `MarketStallBond`, `MarketMidnightLedger`).

Zasady D102 wpisane w S122 i wszystkie 15 kart: PLN, stała cena paliwa z ustawień, stały klient po 3 udanych opłaconych dostawach, 1 profil = 1 firma, raport dnia o północy symulacji (płatność dokładnie o północy w `B-10315` trafia do kolejnej doby).

## Zmienione pliki

W gałęzi `codex-game-triage126-s25`:
- `docs/owner/BACKLOG-S122.md`
- `STATUS.md`
- `artifacts/codex-game-triage126-s25/{zadania/codex-g126-b10301..b10315-s25.md, sciezki.txt, gis.log, WYNIKI.md}`

Poza gałęzią (zgodnie ze zleceniem):
- `C:\Users\matma\Documents\Claude\kamion\artifacts\lead-s25\backlog-reserved.txt` (+15 linii `B-10301`…`B-10315 codex-game-triage126-s25`)
- `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-g126-b10301-s25\task.md` … `codex-g126-b10315-s25\task.md` (15 plików; env.md + card-header-game.txt z podstawioną nazwą + karta)
- `C:\Users\matma\Documents\Claude\kamion\artifacts\lead-s25\queue.txt` (+15 nazw `codex-g126-b10301-s25`…`b10315-s25`)

## Czego nie zrobiłem / otwarte

- Zgodnie z instrukcją pracy równoległej (`Lider 17.12 09:45`) **nie tworzyłem kolejnego planisty** (`triage127`) — lider pilnuje łańcucha; **nie powtarzałem odbioru** `codex-odbior-g51-g53-s25`.
- Nie uruchamiałem Unity ani `build_world` (tylko dokumenty, D107). Implementacja modeli i testy EditMode: `UNVERIFIED` do wykonania kart i zbiorczego odbioru z XML.
- Testy GIS budżetowe uruchomione częściowo (**57/77 passed, 0 failed**); 20 cięższych testów (`frame_budget`, `osowiec`, `suprasl`, `biezenstwa`, `house_roof`, `forest_bakes`, `lod1_wall`, `region`, `triangle_budget`, `authored`, `float_noise`) oznaczono `UNVERIFIED` (pełna komenda dla lidera w `gis.log`).
- Bez zmian wizualnych i PNG (zadanie wyłącznie dokumentacyjne).

## Dowody

- `docs/owner/BACKLOG-S122.md`
- `artifacts/codex-game-triage126-s25/zadania/` (15 kart `codex-g126-b103NN-s25.md`)
- `artifacts/codex-game-triage126-s25/sciezki.txt` (120 rozłącznych ścieżek, 60 nowych)
- `artifacts/codex-game-triage126-s25/gis.log` (57/77 passed, 0 failed, 20 deselected UNVERIFIED)
- `artifacts/lead-s25/backlog-reserved.txt`, `artifacts/lead-s25/queue.txt`, `artifacts/codex-g126-b103NN-s25/task.md`

## Następny krok dla lidera

Po scaleniu `codex-game-triage126-s25` i zakończeniu kart `codex-g126-b10301-s25`…`b10315-s25` sprawdzić cztery pliki każdej karty na badanym SHA oraz uruchomić pełny zestaw GIS (`C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`) i zbiorczy odbiór EditMode D107 (kontrola XML `Game.Tests.EditMode.B10301Tests`…`B10315Tests`).
