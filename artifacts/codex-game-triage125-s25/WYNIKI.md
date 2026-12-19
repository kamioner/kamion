# Fala 125 · codex-game-triage125-s25 · S120

Wynik: przygotowano i zlecono 15 kart **B-10101–10115** (`Handball*`). Na gałęzi ostatni backlog to `S115` (B-9601–9615), w całości zarezerwowany. W równoległych falach: `triage121` = S116 / B-9701–9715 (`TableTennis*`), `triage122` = S117 / B-9801–9815 (`Volleyball*`), `triage123` = S118 / B-9901–9915 (`Floorball*`), `triage126` = S121 / B-10201–10215 (`Archery*`) oraz S122 / B-10301–10315 (`Market*`). Przedział `B-10001–10015` (S119) pozostawiono wolny dla `triage124`. Zaproponowałem **S120** („Turniej piłki ręcznej na Podlasiu”, `docs/owner/BACKLOG-S120.md`). Przed pisaniem kart zarezerwowałem `B-10101–10115` w `artifacts/lead-s25/backlog-reserved.txt`.

Gałąź `codex-game-triage125-s25`. Main w chwili startu: `68e0cc5cb2`. Bazowy HEAD worktree: `8d229fc7d0`. Commit `BACKLOG-S120.md` i 15 kart: `64343caac6`. D107: bez Unity. D102 wpisane w S120 i w każdą kartę.

## Liczby przed / po

| Metryka | przed | po |
|---|---|---|
| Rezerwacje B-10101–10115 w `backlog-reserved.txt` | 0 | 15 |
| Karty `codex-g125-b101NN-s25.md` w `zadania/` | 0 | 15 |
| Unikalne ścieżki zapisu w `sciezki.txt` | 0 | 60 |
| Istniejące pliki docelowe w worktree | 0 | 0 |
| Trafienia `Handball*` / `B101xx` w `Gameplay` i `EditMode` (worktree i main) | 0 | 0 |
| Kolizje w `sciezki.txt` innych fal `triage*` (4980 ścieżek) | — | 0 |
| Trafienia `Handball` / `B101` w kartach UI, ruchu AI, KTL, kierownic | — | 0 |
| Pliki `artifacts/codex-g125-b101NN-s25/task.md` | 0 | 15 |
| Wpisy `codex-g125-b101NN-s25` w `queue.txt` | 0 | 15 |
| GIS `--collect-only` (4 pliki budżetowe) | — | 77 tests collected (87,18 s) |
| GIS pełny zestaw (`wgpy.cmd`) | — | **75 passed, 2 skipped**, 0 failed (671,65 s) |

## Kolejność i zależności

Kolejka rosnąco `B-10101`…`B-10115`. Wszystkie 15 kart może ruszyć równolegle: każda przyjmuje pełne dane scenariusza, a jedyną zależnością projektową poza biblioteką standardową jest odczyt `game/Assets/_Project/Gameplay/CargoFit.cs`. Brak zależności między kartami tej fali; ścieżki zapisu rozłączne (każda karta: własny `Gameplay/Handball*.cs` + `.meta` + `Tests/EditMode/B101NNTests.cs` + `.meta`).

- `B-10101`–`B-10108`: kompletacja i załadunek (`HandballJerseyMatch`, `HandballBallSize`, `HandballPostGuards`, `HandballTapeCuts`, `HandballResinPeak`, `HandballBibLots`, `HandballBoardSlots`, `HandballCartLift`).
- `B-10109`–`B-10112`: zatoka rozładunkowa, otwarcie boiska, dostęp do palet od tyłu i objazd po zapasowe piłki (`HandballDockWindow`, `HandballCourtRelease`, `HandballRearUnload`, `HandballSpareBalls`).
- `B-10113`–`B-10115`: piecza nad stoperami sędziowskimi, kaucje za komplety bramkarskie i raport dobowy (`HandballTimerCustody`, `HandballGoalieBond`, `HandballMidnightLedger`).

Zasady D102 wpisane w S120 i wszystkie 15 kart: PLN (w groszach), stała cena paliwa z ustawień, stały klient po 3 udanych opłaconych dostawach, 1 profil = 1 firma, raport dnia o północy symulacji (płatność dokładnie o północy w `B-10115` trafia do kolejnej doby).

## Zmienione pliki

W gałęzi `codex-game-triage125-s25`:
- `docs/owner/BACKLOG-S120.md`
- `STATUS.md`
- `artifacts/codex-game-triage125-s25/{zadania/codex-g125-b10101..b10115-s25.md, sciezki.txt, gis.log, WYNIKI.md}`

Poza gałęzią (zgodnie ze zleceniem):
- `C:\Users\matma\Documents\Claude\kamion\artifacts\lead-s25\backlog-reserved.txt` (+15 linii `B-10101`…`B-10115 codex-game-triage125-s25`)
- `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-g125-b10101-s25\task.md` … `codex-g125-b10115-s25\task.md` (15 plików: `env.md` + `card-header-game.txt` z podstawioną nazwą + treść karty)
- `C:\Users\matma\Documents\Claude\kamion\artifacts\lead-s25\queue.txt` (+15 nazw `codex-g125-b10101-s25`…`b10115-s25`)
- Kopia dowodów: `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-game-triage125-s25\{zadania,sciezki.txt,gis.log,WYNIKI.md}`

## Dowody

- `docs/owner/BACKLOG-S120.md`
- `artifacts/codex-game-triage125-s25/zadania/` (15 kart)
- `artifacts/codex-game-triage125-s25/sciezki.txt` (60 rozłącznych ścieżek)
- `artifacts/codex-game-triage125-s25/gis.log` (`75 passed, 2 skipped in 671.65s`, exit 0)
- `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-game-triage125-s25\`
- `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-g125-b10101-s25\task.md` … `b10115-s25\task.md`

Komenda GIS:
`cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`

## Czego nie zrobiono

- Zgodnie z instrukcją pracy równoległej (`Lider 17.12 09:45`) **nie utworzono następnego planisty** (lider pilnuje łańcucha) i **nie powtórzono odbioru** `codex-odbior-g51-g53-s25`.
- Zadanie wyłącznie dokumentacyjne (D107): nie uruchamiano Unity, `build_world` ani `visual-qa` (brak zmian wizualnych i PNG).
- Implementacje modeli C#, testy EditMode i XML Unity: `UNVERIFIED` do wykonania kart i zbiorczego odbioru D107.
- Przy 2 pominiętych testach GIS (`skipped`) nazwy i powody nie były wyświetlone przez flagę `-q`.
- Nie pushowano i nie scalano na `main`. Nie zmieniano `ProjectSettings/`, `Packages/` ani `.asmdef`.

## Następny krok dla lidera

Scalić gałąź `codex-game-triage125-s25` (`docs/owner/BACKLOG-S120.md` i dowody w `artifacts/codex-game-triage125-s25/`). Kolejka `artifacts/lead-s25/queue.txt` zawiera już 15 zleceń `codex-g125-b10101-s25`…`codex-g125-b10115-s25`. Po wykonaniu kart sprawdzić cztery pliki każdej karty na badanym SHA według `sciezki.txt`, `WYNIKI.md` i `cli.status`, a następnie uruchomić zbiorczy EditMode D107 (`pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`) z kontrolą XML dla `Game.Tests.EditMode.B10101Tests`…`B10115Tests`.
