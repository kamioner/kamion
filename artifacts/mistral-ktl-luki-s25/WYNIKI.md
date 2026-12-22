# WYNIKI — mistral-ktl-luki-s25 · Dlaczego 100 kafli planu etapu 3 nie ma pliku .ktl

Gałąź `mistral-ktl-luki-s25`, worktree `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-ktl-luki-s25`. **Tylko odczyt**: brak zmian w kodzie, `Data/raw`, `Data/Regions/*/generated`, `ProjectSettings`, `HANDOVER.md`; nic nie eksportowano ani nie pobierano (żadnych nowych danych, żadnego eksportu KTL); F: czytane tylko read-only. Bez Unity i build_world. Python tylko przez `wgpy.cmd` / `uv run --no-project python`.

Źródło luk: `artifacts/mistral-audyt-plikow-ktl-s25/ktl-gaps.csv` (100 × `plan_missing_on_disk` + 2 × `on_disk_not_in_manifest`). Zakres: 100 luk + `podlaskie-066-100` + `podlaskie-068-116` + 2 pliki spoza manifestu (`podlaskie-115-072`, `podlaskie-115-073`) = **104 kafle przeanalizowane**.

## Wynik — przyczyna per kafel (pełna tabela: `przyczyny-luki-ktl.csv`)

| Grupa | Liczba | Kafle | Przyczyna |
|---|---:|---|---|
| `BLAD_EKSPORTU` | 22 | 110-088/089, 111-082/084/087/090, 112-086/087/088, 113-081/082/085/086, 114-075/083/084/085, 116-081, 116-083, 119-086, 123-087/088 | Fala 2 (eksport2) padła wyjątkiem `ValueError: invalid quantized footprint` z `tools/worldgen/ktl/footprints.py:135` — zdegenerowany obrys budynku BDOT10k powiatu **2005** (śladowy wielokąt) po kwantyzacji do siatki 4 cm; 20 kafli ma ten wyjątek w logach partii (eksport2-035/036/037/039/041), 6 kafli **nadal reprodukuje** ten błąd w bieżącym kodzie (weryfikacja `verify_all.py`: 112-086, 112-087, 114-084, 116-081, 116-083, 123-087) |
| `BLAD_EKSPORTU_PARTII` | 78 | pozostałe luki z wierszy 115–117 (głównie 115-074…115-119, 116-073…116-116, 117-073/074) | Dane są już kompletne (avail READY, nodata=0, footprints OK), ale wszystkie te kafle były w jednej liście karty **codex-ktl-eksport2-038-s25**, która padła na `ValueError` na kaflu `podlaskie-115-074` (bud. `7eb271a9-…`) **przed dotarciem do nich** — pliki nigdy nie powstały. Ich blokada z fali 1 (`nmt:…`, `bdot:2005`) była historycznym brakiem danych, rozwiązanym pobraniem 20–21.12 |
| `BRAK_DANYCH` | 1 | `podlaskie-066-100` | Poza planem etapu 3 (katalog `Data/Regions/podlaskie-066-100` = region etapu 1/2 → wykluczony z `grid.etap3_ids()`, nigdy nie zlecony, cards=0) **oraz** brak arkusza NMT `N-34-105-A-c-4-2` — godło jest w skorowidzu WFS GUGiK 2018–2025 (najnowszy 2025-04-26), tylko nie pobrane |
| `BRAK_MANIFESTU_PLANU` | 1 | `podlaskie-068-116` | Jak wyżej: region etapu 1/2, poza planem etapu 3, nigdy nie zlecony; dane teraz kompletne (READY) |
| `BRAK_MANIFESTU` | 2 | `podlaskie-115-072`, `podlaskie-115-073` | Pliki są na F: i bitowo poprawne (audyt: decode OK, sekcje OK), ale **brak wpisów w `manifest.json`** — karta eksport2-038 zapisała oba pliki (21.12 10:57), po czym padła przed `publish()`, więc manifest nie został zaktualizowany |
| `POZA_GRANICA_WOJEWODZTWA` | **0** | — | Dowód: `udzial_wojewodztwa = 1.0` dla wszystkich 100 luk (przecięcie bbox z wielokątem województwa z `Data/Admin/powiaty_prg_podlasie.geojson`), powiaty 2002/2005/2011, `prg` nigdy nie wystąpiło w żadnym logu |

## Komendy naprawy (dokładne, w CSV per kafel)

- 94 luki gotowe do eksportu teraz (100 − 6 nadal padających): lista `luki-do-eksportu.txt`,
  `cmd //c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd tools/worldgen/ktl/export_batch.py --list-file artifacts/mistral-ktl-luki-s25/luki-do-eksportu.txt --out F:/kamion-archiwum/ktl-podlasie` (cwd = worktree; alternatywa z blokadą nodata: przez `artifacts/codex-etap3-dane-s25/retry.py`).
- 6 kafli `luki-blad-footprints.txt`: najpierw decyzja/naprawa `footprints.py` (zdegenerowane pierścienie po kwantyzacji 4 cm — `make_valid`/skip zamiast `raise`; propozycja w WYNIKI karty codex-ktl-eksport2-038-s25), potem eksport pojedynczo `--tiles <kafel>`.
- `podlaskie-115-072/073`: ponowić eksport obu kafli (idempotentny zapis + `publish` manifestu): `… export_batch.py --tiles podlaskie-115-072,podlaskie-115-073 --out F:/kamion-archiwum/ktl-podlasie`, potem `--validate --out F:/… --tiles …` (przed naprawą zgłasza „outside snapshot”).
- `podlaskie-066-100`: pobrać arkusz `https://opendata.geoportal.gov.pl/NumDaneWys/NMT/82040/82040_1690933_N-34-105-A-c-4-2.asc` → `Data/raw/gugik/ktl-s25/` + wpis w `Data/SourceManifests/gugik-nmt-ktl-s25.json`, potem eksport kafla. `podlaskie-068-116`: decyzja lidera, dane gotowe, komenda `--tiles podlaskie-068-116`.

## Dowody (wszystkie w `artifacts/mistral-ktl-luki-s25/` worktree + kopia w main `artifacts/mistral-ktl-luki-s25/`)

- `przyczyny-luki-ktl.csv` — 104 wiersze, pogrupowane, z przyczyną i komendą naprawy per kafel; `luki-do-eksportu.txt` (94), `luki-blad-footprints.txt` (6).
- `analysis.py/.json/.csv/.out.log` — per-kafel stan: plan etapu 3, katalog regionu, dysk F:, manifest F:, dostępność teraz (replika `export_batch.availability`: indeks 4315 arkuszy NMT z `Data/raw/gugik` + extra roots, powiaty z PRG, BDOT, OSM PBF), `extended.csv` (nodata), udział województwa, karty, w którymi kafel był zlecony.
- `log_hits.json` — przeparsowane linie OK/BLOCKED/ERROR z logów wszystkich 173 kart `codex-ktl-*-s25` (wave 1 + wave 2).
- `verify_ve*.py/.json`, `verify_all.py/.json/.log` — replikacja `footprints.export` na BDOT 2002/2005/2011 per kafel: 6/104 kafli nadal RAISE (`invalid quantized footprint` / `collapsed ring`), reszta OK.

## Czego nie zrobiłem / oznaczenia

- Nic nie eksportowałem ani nie pobierałem (zadanie tylko odczyt) — komendy naprawy są **nieprzetestowane w tym zadaniu** (`UNVERIFIED` jako wykonanie; składnia zgodna z `export_batch.py --help`/użyciem w kartach).
- `footprints.export` testowane tylko na warstwie budynków BDOT (sekcja 2) — pełny `export_tile` (graf/NMT/punkty) nie był uruchamiany; poza zakresem odczytu 100 luk mogłyby paść inne błędy (np. `NMT has gaps`) — `UNVERIFIED`.
- Dla 16 kafli z `BLAD_EKSPORTU`, które w bieżącym kodzie już przechodzą `footprints.export`: przyczyną historyczną jest wyjątek z logów wave-2 (wtedy kod w worktree karty był inny); obecnie wystarczy sam re-export.
- Nie ruszałem `HANDOVER.md`, `Data/raw/derived`, F: (zapis), `ProjectSettings/`, q9/q10 (`World/Runtime/Procedural`, `Streaming/Ktl*`).

## Następny krok dla lidera

1. Zdecydować naprawę `tools/worldgen/ktl/footprints.py` dla zdegenerowanych obrysów BDOT 2005 (6 kafli nadal RAISE) — wtedy wszystkie 100 luk można domknąć jednym `--list-file`.
2. Uruchomić eksport `luki-do-eksportu.txt` (94 kafle) do `F:\kamion-archiwum\ktl-podlasie` i re-export `115-072/073` (dopisanie do manifestu), potem `--validate`.
3. Pobrać arkusz `N-34-105-A-c-4-2` i zdecydować los `podlaskie-066-100` / `podlaskie-068-116` (regiony etapu 1/2 poza planem etapu 3).
