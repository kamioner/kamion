# KTL etap 3 · partia 009 · codex-ktl-eksport-009-s25 — WYNIKI

Gałąź `codex-ktl-eksport-009-s25`, worktree `codex-ktl-eksport-009-s25`, HEAD `4966936991` + końcowy commit. Bez Unity (D107), bez build_world, bez visual-qa. Wynik na `F:\kamion-archiwum\ktl-podlasie`. Bez zapisu do `Data/raw/derived` ani `Data/Regions/*/generated`.

## Integracja biblioteki (wymóg zlecenia)

- `git merge main` → fast-forward do `b36e8c90c5`. main zawiera już karty q4 (merge `1e3d3a7063 codex-ktl-q4-09-s25`): poprawiona biblioteka = `tools/worldgen/ktl/export_batch.py` v2 (`GENERATOR_VERSION = 2`) + `schema.decode` z limitem `MAX_TILE_BYTES`.
- `codex-etap3-plan-s25` i `codex-ktl-q4-08-s25` formalnie nie są w main, ale względem main brakuje z nich tylko `tools/worldgen/ktl/check_offline.py` — przywrócony komendą `git checkout codex-etap3-plan-s25 -- tools/worldgen/ktl/check_offline.py` (biblioteka zostaje w wersji HEAD, jak w scaleniu `c0ffe8b145`). `tests/gis/test_ktl_export_batch.py` z etap3-plan celowo **nie** został przywrócony: assertuje `generator_version == 1`, co jest niezgodne z biblioteką v2 z main (przywrócenie dałoby czerwony test).
- `uv pip install --target artifacts/codex-etap3-plan-s25/deps --python-version 3.12 --only-binary :all: lz4==4.4.5` — OK; dodatkowo to samo do `artifacts/codex-ktl-q4-05-s25/deps` (ścieżka `DEPS` w `export_batch.py`). Oba katalogi są w `.gitignore`.
- `tiles.txt`: 100 unikalnych kafli, SHA-256 `45f3c2d97f4ab3e5885293ef60a48a0bd13debb2258c2ff7a608810f25b98b27`.

## Kontrola danych przed eksportem (`check.log`)

`export_batch.py --check --list-file artifacts/codex-ktl-eksport-009-s25/tiles.txt` → `{"checked": 100, "ready": 1}`, rc=1.

- Jedyny ready: `podlaskie-079-118`.
- 99 BLOCKED, wszystkie z powodu brakujących arkuszy NMT: 171 potrzebnych godło, 374 w indeksie lokalnym, **157 brakujących**; skan `F:\kamion-archiwum\Data-raw` + `F:\kamion-archiwum\cache-prep` (493 godło) nie zawiera żadnego z brakujących (`probe_data.log`, FOUND=0). Część kafli ma też `bdot:` dla teryt 1429/2010/2012/2805/2813/2818 (sąsiednie powiaty mazowieckie/warmińsko-mazurskie bez lokalnych `bdot10k-*`).
- OSM: `Data/raw/osm/podlaskie-261108.osm.pbf` SHA-256 `0ff26cd4…c3869d` zgodny z `Data/SourceManifests/osm-geofabrik-podlaskie.json` → `cached_pbf()` OK.

## Eksport (`export.log`, rc=0)

`export_batch.py --list-file artifacts/codex-ktl-eksport-009-s25/tiles.txt --out F:\kamion-archiwum\ktl-podlasie`
→ `{"exported": 1, "blocked": 99, "seconds": 134.788, "bytes": 767091, "over_target": []}`

| miara | wartość |
|---|---|
| OK | **1** |
| BLOCKED | **99** (w logu i `last-run.json`, bez pustych `.ktl`) |
| bajty min/max (OK) | 767091 / 767091 B (~0,73 MB/kafel vs cel 2 MB, `over_target=false`) |
| SHA-256 (jedyny OK) | `72a0b8967fb2f478716109cff3c1612254a4381fb8461b72c9a3669b643c70da` |
| czas eksportu | 134,788 s całość, kafel 8,303 s |
| manifest.json na F: | schema 2, generator 2, library 1, `library_sha256` `ea0a11b59bc3365d4f0e3f9c2ea37a21c688fbbcb824d66904b29c50d9e686d4`, 4 kafle (3 z karty q4-05 + `podlaskie-079-118`) |

OK `podlaskie-079-118`: `base_cm` 11145, counts `{graph: 1, buildings: 2, cover: 66, nmt_bytes: 407218, points: 15883}`.

## Kontrola offline 3 losowych kafli (ziarno 20261219+9)

`check_offline.py --dir F:\kamion-archiwum\ktl-podlasie podlaskie-080-095 podlaskie-080-091 podlaskie-080-111`
→ rc=1, `FileNotFoundError` dla `podlaskie-080-095.ktl` (`offline_sampled.log`) — **wszystkie 3 wylosowane kafle są BLOCKED**, plików nie ma (brak pustego zapisu).

Zgodnie ze zleceniem sprawdzono inny OK kafel z partii:
`check_offline.py --dir F:\kamion-archiwum\ktl-podlasie podlaskie-079-118` → **rc=0**:
`podlaskie-079-118 767091 B 72a0b8967fb2f478716109cff3c1612254a4381fb8461b72c9a3669b643c70da sections=[1, 2, 3, 4, 5, 7]` (`offline_ok.log`).
SHA-256 pliku na F: zgodny z `export.log` i `manifest.json` (weryfikacja `sha256sum`). Czytnik `schema.decode` (nie C# `KtlReader` — inny katalog sekcji).

## Testy

`wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`
→ **77 passed in 171.67 s**, rc=0 (`tests.log`).

## Zmienione pliki (gałąź)

- `tools/worldgen/ktl/check_offline.py` — nowy, przywrócony z `codex-etap3-plan-s25` (jedyna brakująca część względem main).
- `STATUS.md`, `artifacts/codex-ktl-eksport-009-s25/`: `tiles.txt`, `WYNIKI.md`, `check.log`, `probe_data.py`, `probe_data.log`, `export.log`, `offline_sampled.log`, `offline_ok.log`, `tests.log`.
- Bez zmian w `game/ProjectSettings/`, `game/Packages/`, `.asmdef`, `Data/` (junctiony do main nietknięte).

## Przed / po

- Przed (poprzednie uruchomienie, commit `3cd1e62f04`): eksporter niedostępny po merge main → 0 plików partii na F:, BLOCKED 100 na etapie integracji, manifest/last-run nietknięte.
- Po: biblioteka v2 z main + `check_offline.py`, eksport wykonany: **OK=1** (`podlaskie-079-118`, 767091 B), **BLOCKED=99** z powodami w `last-run.json`, manifest zaktualizowany do generator 2, kontrola offline OK kafla rc=0, testy 77/77.

## Czego nie zrobiono

- Nie pobierano brakujących danych z GUGiK (157 arkuszy NMT, BDOT dla 6 powiatów) — poza zakresem zlecenia; WFS geoportalu odpowiada 200, więc pobranie jest możliwe, gdy lider zleci partię danych. Stąd 99 BLOCKED to wynik kontroli danych, nie błąd eksportera.
- `tests/gis/test_ktl_export_batch.py` z `codex-etap3-plan-s25` nieprzywrócony (wymaga `generator_version == 1`; main ma v2) — do aktualizacji przy scalaniu etap3-plan na main.
- Unity / build_world / visual-qa nieuruchamiane (D107) — `UNVERIFIED`.

## Następny krok dla lidera

1. `git merge --no-ff codex-ktl-eksport-009-s25` (niesie `check_offline.py`); przy scalaniu `codex-etap3-plan-s25` na main rozstrzygnąć bibliotekę na wersję HEAD (v2, jak w `c0ffe8b145`) i podnieść `generator_version == 1` → 2 w `test_ktl_export_batch.py`.
2. Zlecić pobranie NMT/BDOT dla wierszy 079–081 (i kolejnych partii) do stagingu `artifacts/codex-ktl-q4-05-s25/{nmt,bdot}` w worktree — wtedy partie 010+ nie będą wracać z exported=0/1.
3. Partie 010–020 mają te same kroki w toku (same braki danych).
