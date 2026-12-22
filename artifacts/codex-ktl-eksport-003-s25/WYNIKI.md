# KTL etap 3 · partia 003 · codex-ktl-eksport-003-s25 — WYNIKI (wznowienie po scaleniu zależności)

Gałąź `codex-ktl-eksport-003-s25`, HEAD `a82ee6a3ec` + końcowy commit (patrz STATUS.md). Bez Unity (D107), bez build_world, bez visual-qa — zgodnie ze zleceniem.

## Integracja zależności (krok wznowienia)
- `git merge main` → fast-forward do `b36e8c90c5`. main zawiera już scalenia `codex-ktl-q4-05/06/07/09-s25`: eksporter KTL2 v2 (`GENERATOR_VERSION=2`, zamek szwu `seam.lock_tile`) oraz utwardzony `schema.decode` (kontrola pustego katalogu, `MAX_TILE_BYTES`, limit `stored`). `export_batch.py` na main wspiera `--list-file`.
- `codex-etap3-plan-s25` nie jest w main jako gałąź, ale jego biblioteka weszła przez q4; brakujący `tools/worldgen/ktl/check_offline.py` przywrócono z `733f04305c` (`git checkout 733f04305c -- tools/worldgen/ktl/check_offline.py`) — ten sam wzorzec co w `codex-ktl-eksport-020-s25` (merge z zachowaniem export_batch.py/schema.py z HEAD). Czytnik offline = `schema.decode`, sekcje {1,2,3,4,5,7} — zgodne z eksporterem v2. C# KtlReader nieużywany (inny katalog sekcji).
- `codex-ktl-q4-08-s25` nadal NIE w main — dotyczy tylko runtime `TileProbe.cs`/`TileScheduler.cs` + `tools/tilelab` (eksperyment lab), nie biblioteki eksportu; eksport KTL go nie wymaga.
- lz4 4.4.5 (cp312, only-binary) zainstalowane do `artifacts/codex-etap3-plan-s25/deps` (wg zlecenia) oraz `artifacts/codex-ktl-q4-05-s25/deps` (ścieżka DEPS eksportera z main).

## Lista kafli
- `artifacts/codex-ktl-eksport-003-s25/tiles.txt`: 100 linii, 100 unikalnych ID, dokładnie lista z zadania (diff vs wzorzec = 0). SHA-256 `d98cc92d11f895cebe58c13f4daaa959b2754c155420fd2cddfe59d6f3c2026d`.

## Wynik eksportu (kontrola danych — partia w całości BLOCKED)
Komenda: `wgpy.cmd tools/worldgen/ktl/export_batch.py --list-file artifacts/codex-ktl-eksport-003-s25/tiles.txt --out F:\kamion-archiwum\ktl-podlasie` (log `export.log`, rc=1).

- **OK / exported: 0 · BLOCKED: 100** · rc=1 · czas `55.622 s` · bajty `0` · over_target `[]` — `last-run.json` na F: z `exported=0, blocked=100` (taki wynik = kontrola danych, nie pusty zapis; kod 1 zgodny ze zleceniem).
- Powody blokad: **100/100 brak NMT** (148 unikalnych arkuszy 1:5000 `N-34-117-A-a-*`, `N-34-105-A-*`, `N-34-105-C-*` — żaden nie istnieje lokalnie w `Data/raw/gugik`+extra, sprawdzone też całe F: i C:); **53/100 brak BDOT** (TERYT 2006, 1416, 2062, 2816). OSM PBF i PRG OK (brak powodów `osm`/`prg`).
- Brak pustych .ktl: katalog F: przed 5 plików → po moim przebiegu 5 plików (inny, równoległy batch dopisał własny kafelek `podlaskie-079-118.ktl` po moim zapisie — katalog współdzielony). `manifest.json` NIE zmieniony przez partię 003 (write_manifest nie wywołany przy 0 raportach; SHA przed `f82dc52fdbb6c9cbc6d282c5746afc3c82fc38f8286efcc0bd93fd95c72ab6d5`).
- Bajty min/max kafli: **niedostępne (0 OK)**. SHA-256 kafli: brak. Cel ~2 MB/kafel: niezmierzony.

## Kontrola offline 3 kafli (ziarno 20261219+3): podlaskie-066-089, podlaskie-064-117, podlaskie-064-101
- Wszystkie 3 są **BLOCKED** (brak NMT) → brak plików `.ktl`. `check_offline.py --dir F:\kamion-archiwum\ktl-podlasie podlaskie-066-089 podlaskie-064-117 podlaskie-064-101` → rc=1, `FileNotFoundError: podlaskie-066-089.ktl` (log `check_offline.log`). Partia 003 nie ma żadnego kafla OK, więc nie ma zamiennika — **zapisano BLOCKED**.
- Sanity check czytnika na kaflach z innych partii (`check_offline_existing.log`): `podlaskie-077-093` 1 195 364 B `bc4ebcf2…`, `podlaskie-078-120` 928 388 B `374f0b14…`, `podlaskie-081-119` 993 932 B `4e392665…` — wszystkie dekodują przez `schema.decode`, sekcje `[1, 2, 3, 4, 5, 7]`, SHA zgodne z `manifest.json`. Czytnik offline działa poprawnie.

## Testy budżetowe (po merge main)
`wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py` → **77 passed in 155.64s, rc=0** (`budget-resume.log`).

## Zmienione pliki (gałąź)
- `tools/worldgen/ktl/check_offline.py` — przywrócony z `codex-etap3-plan-s25` (`733f04305c`).
- `STATUS.md`, `artifacts/codex-ktl-eksport-003-s25/` (tiles.txt, WYNIKI.md, check.log, export.log, export_rc.txt, check_offline.log, check_offline_rc.txt, check_offline_existing.log, budget-resume.log, f_before.txt, f_after.txt, f_sha_before.txt).
- Bez zmian w `game/ProjectSettings/`, `game/Packages/`, `.asmdef`, `Data/raw/derived`, `Data/Regions/*/generated`.

## Czego nie zrobiłem
- Unity / build_world / visual-qa — wykluczone (D107, zlecenie „Bez Unity”).
- Eksportu kafli — niemożliwy: 0/100 gotowych (brak NMT/BDOT w archiwum dla tego obszaru).
- Scalania `codex-ktl-q4-08-s25` / `codex-etap3-plan-s25` do main — poza moimi uprawnieniami (lider); q4-08 nie jest wymagane do eksportu.

## Następny krok dla lidera
1. Zlecić prep danych dla obszaru partii 003: NMT 1:5000 arkusze `N-34-117-A-a-*` i `N-34-105-A-*`/`C-*` (powiaty 2014/2007/1416/2006/2062/2816) + BDOT10k dla brakujących TERYT (2006, 1416, 2062, 2816) do `Data/raw/gugik`.
2. Po prep wznowić: `git merge main`, potem komenda eksportu z tego raportu i `check_offline.py` na wylosowanych kaflach.
3. Scalić gałąź `codex-ktl-eksport-003-s25` do main (zawiera tylko check_offline.py + STATUS + artefakty).
