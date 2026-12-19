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
