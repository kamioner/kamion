# WYNIKI — codex-ktl-eksport2-027-s25 (eksport KTL etapu 3, partia 027, eksport2)

Gałąź: `codex-ktl-eksport2-027-s25` (worktree `codex-ktl-eksport2-027-s25`). Bez Unity (D107), bez build_world. Wynik na `F:\kamion-archiwum\ktl-podlasie`.

## Komenda
```
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd "C:\Users\matma\Documents\Claude\kamion\artifacts\codex-etap3-dane-s25\retry.py" --list-file "C:\Users\matma\Documents\Claude\kamion\artifacts\codex-ktl-eksport2-027-s25\tiles.txt" --out F:\kamion-archiwum\ktl-podlasie
```
(stdout → `export.log`, runner: `run-export.cmd`; cwd = worktree partii)

## Wynik eksportu (run 2, zakończony exit 0)
- **OK: 99 kafli, BLOCKED: 1** (`podlaskie-100-156`, `nodata:649276` z `extended.csv` — NoData → BLOCKED, bez pustego .ktl; pliku `podlaskie-100-156.ktl` na F: nie ma).
- Czas: **1106,937 s** (last-run.json). Bajty razem: **80 396 752 B**.
- Rozmiar kafli OK: **min 378 344 B, max 1 294 344 B, średnia 812 088 B** — wszystkie poniżej celu 2 MB (`over_target: []`).
- `last-run.json` na F:: `{"exported": 99, "blocked": 1, "seconds": 1106.937, "bytes": 80396752, "over_target": []}` (plik współdzielony z równoległymi partiami).
- Manifest `F:\kamion-archiwum\ktl-podlasie\manifest.json`: schema=2, **generator=2, library=1**, `library_sha256=ea0a11b59bc3365d4f0e3f9c2ea37a21c688fbbcb824d66904b29c50d9e686d4` (= SHA-256 `ktl-library-1`, zweryfikowane). Zapis manifestu pod lockem `.ktl2-manifest.lock` (retry.py).

## Kontrola 3 kafli (ziarno 20261219+27) — schema.decode, sekcje 1,2,3,4,5,7
`check_offline.py` nie istnieje w tym worktree → weryfikacja bezpośrednio przez `schema.decode` (`verify_decode.py` → `verify.log`), rc=0, `VERIFY: OK`:

| kafel | bajty | SHA-256 | sekcje | sha==manifest |
|---|---|---|---|---|
| podlaskie-100-125 | 962 372 | aecc4d22281f3a7a49db3cfae2d19be0502929b36a522b8c0218e2f65a39110e | {1:27, 2:81, 3:38, 4:1, 5:2873, 7:1} | tak |
| podlaskie-101-089 | 776 709 | 9c0a8ba65fc34fd121c85f6d384b28932627a5d7120970cb296c5b6e16cd8221 | {1:24, 2:199, 3:110, 4:1, 5:2949, 7:1} | tak |
| podlaskie-101-067 | 562 645 | 6513d6f019626cc1620de79c2a2062730b0c9a32004c91f8b9a93a47e21917b5 | {1:1, 2:25, 3:39, 4:1, 5:6783, 7:1} | tak |

Dla każdego: `schema.decode` przeszło (magic, CRC32 sekcji, zakresy, rozmiar), `set(sections)=={1,2,3,4,5,7}`, bajty i SHA-256 zgodne z manifest.json, header generator=2 library=1.

## Zmiany w gałęzi (tylko worktree/gałąź zadania)
- `tools/worldgen/ktl/export_batch.py`: guard `math.isfinite(storeys) and storeys > 0` dla BDOT `LICZBAKONDYGNACJI` w `building_features` — run 1 crashnął na `podlaskie-100-127` (`ValueError: cannot convert NaN to integer` w `footprints._units`; NaN było truthy). NaN/<=0 = brak danych → wysokość domyślna 6.0 m. Dane źródłowe nietknięte. Commit `887487680e`.
- Biblioteka KTL była już poprawiona w HEAD (generator 2, `schema.decode` z kontrolą CRC/MAX_TILE_BYTES/pustych sekcji); `codex-ktl-q4-04-s25` scalony; zgodnie z „bez scalania” nie mergowałem `codex-etap3-plan-s25`/`codex-ktl-q4-08-s25` (ich zawartość ktl jest starsza/supersedowana w HEAD; `check_offline.py` użyłem przez `schema.decode`).

## Testy
`pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py` → **77 passed in 79,85 s** (`tests.log`, exit 0).

## Pliki dowodowe (ten katalog)
`export.log` (run 2, 99×OK + 1×BLOCKED + summary), `export-run1.log` (crash NaN na 100-127), `verify.log`, `tests.log`, `run-export.cmd`, `verify_decode.py`, `tiles.txt` (lista 100 kafli).

## Czego nie zrobiono
- Brak Unity/build_world (D107) — pętla wizualna visual-qa nie dotyczy tej partii; slot `heavy` nie był potrzebny.
- Nie pushowano, nie scalano, nie ruszano main/innych worktree; `Data/raw/derived` i `Data/Regions/*/generated` nietknięte (tylko odczyt przez junctiony).
- `podlaskie-100-156` zostaje BLOCKED do czasu uzupełnienia danych NMT (649 276 węzłów NoData) — decyzja lidera.

## Następny krok dla lidera
Scalić gałąź `codex-ktl-eksport2-027-s25` (3 commity WIP: recon, fix NaN, STATUS). Partie równoległe współdzielą `last-run.json`/manifest na F: — scalanie kolejności partii bez zmian.
