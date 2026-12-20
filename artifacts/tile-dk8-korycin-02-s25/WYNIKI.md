# tile-dk8-korycin-02-s25 — DK8 Katrynka → Korycin, odcinek 1 (ADR 1003, plan d67-etap5)

Gałąź `tile-dk8-korycin-02-s25`, HEAD `c4b7ac4954` (5 commitów WIP, bez push/merge). Worktree własny; zmiany tylko w `Data/Regions/dk8-korycin-02/`, `Data/SourceManifests/dk8-korycin-02-far-field.manifest.json`, `docs/adr/1003-dk8-korycin-02.md`, `STATUS.md`, `artifacts/tile-dk8-korycin-02-s25/` + produkt ID `game/.../Nav/dk8-korycin-02_route.bytes(.meta)`. ProjectSettings/Packages/asmdef nietknięte; brak kasowania `.meta`; junctiony `Data/raw` nie przepinane na F:.

## Wynik

Kafel zbudowany end-to-end po stronie GIS: staging z cache F: (SHA 12/12), `build_region --offline-index` EXIT 0, `build_world --context --refresh-restrictions` EXIT 0 (565 s), `--check-route` OK, export-route OK, testy budżetowe **77 passed / 84,81 s EXIT 0**, topview 6/6 kadrów zgodne z orto. Audyt szwów/zakazów/mostów/budów czysty (poniżej).

## Liczby przed → po

| Miara | Przed | Po |
|---|---:|---:|
| Produkty kafla (`build_manifest.json`, `generated/`) | 0 (definition_only) | 12 plików region + 10 generated + route_start |
| Graf | brak | 9 węzłów / 7 krawędzi (DK8 trunk ×4, residential ×2, unclassified ×1) |
| Budynki | 0 | 73 |
| Teren NMT | brak | missing_samples 0 (z 123,52–178,98 m; margines 32 m), origin z 138,17 |
| Orto | brak | 8192² px 0,25 m, missing_pixels 0 |
| World GLB | brak | 64 chunki, 342 MiB High / 90 MiB Low; KRTG 1,3 KB |
| Trasa | route_endpoints tylko | check-route OK (7 węzłów), route_start 1103 pkt / 2204,37 m |
| Testy budżetowe (4 pliki) | — | 77 passed, EXIT 0 |
| Staging cache F: | 0 lokalnie | 12 plików w prywatnym `Data/raw`, SHA 12/12 OK |

## Szwy, zakazy, mosty, budowy (audit.json, OSM 261108 © OSM contributors ODbL)

- **Szew E x=776971 → dk8-korycin-01, plan (776971,0; 604291,6)**: oś DK8 (way 808947563) przecina dokładnie w punkcie planu; po obu stronach te same 3 way (808947563 trunk 8, 208063104 residential, 266117819 unclassified) z tymi samymi atrybutami (klasa/pasy/oneway) i te samymi 3 węzłami szwu; oneway=no → obie strony. ZGODNE.
- **Szew N y=605439 → dk8-korycin-03, plan (776608,1; 605439,0)**: way 337082099 przecina dokładnie w punkcie planu. Sąsiad jeszcze definition_only — porównanie po obu stronach po jego buildzie (kolejność kolejki). OCZEKUJE NA dk8-korycin-03.
- **Zakazy dla ciężarówek**: tylko `maxaxleload=11.5` na 4 odcinkach DK8 w kaflu (zgodne z hgv.csv); 0 relacji restriction; brak hgv/maxweight/maxheight w kaflu (way z maxweight=10/8 z planu są poza kaflem). Nacisk osi vs 11,5 t: UNVERIFIED.
- **Mosty**: 0 w kaflu (OSM i graf). **Budowy**: 0 way construction/proposed w kaflu+50 m.
- **Zasięg OSM**: kafel w pełni w nagłówku PBF (WGS84).

## Dowody (artifacts/tile-dk8-korycin-02-s25/, kopia w repo głównym)

`hashes.csv` (SHA staging), `ingest.log`, `build_region.log`, `build_world.log`, `check-route.log`, `export-route.log`, `tests.log` (77 passed), `audit.py/.json/.log`, `junction_checks.authored.json` + `topview/` (6 JPG side-by-side orto|GLB, obejrzane), `import-region.log` (próba Unity), `stage-dk8-korycin-02.ps1`, `copy-library.cmd`.

## Czego nie zrobiono (i dlaczego)

1. **Import Win64 / visual-qa Unity (High clear+overcast) — ODBIÓR PLAYERA OCZEKUJĄCY.** Import wymaga uzgodnienia z liderem, a ponadto batchmode Unity na main jest teraz zablokowany preegzystującymi błędami kompilacji w cudzych plikach testowych EditMode (B3110/B3209 CS1503, B6508/B7303 kolizja `Platform`↔`Game.Platform`, B9611/B9707/B9711/B9808 — zweryfikowane na main tylko offline, D107; log: `import-region.log` + `artifacts/logs/import-region-dk8-korycin-02-20261220-0236*.log`). Tymczasowy lokalny patch jednego pliku został wycofany przed commitem. Zamiast tego wizualna kontrola po stronie GIS: topview 6/6 zgodne z orto. „Przed” nie istnieje — kafelek był definition_only.
2. **Szew N po obu stronach** — czeka na build dk8-korycin-03 (zależność kolejki).
3. `fidelity/run.py` (fidelity_qa.json) nie uruchomiony — osobny ciężki job; wymagane testy zielone bez niego.
4. Przejazd zestawu przez szew E przy odłączeniu sąsiada (ADR 0224/0275/0319) — do jazdy po imporcie.

## Następny krok dla lidera

1. `git merge --no-ff tile-dk8-korycin-02-s25` (ADR 1003 + region + manifesty + dowody); produkty `Data/raw/derived/dk8-korycin-02/` są już we wspólnym junctionie main (560 MB) — można zachować albo odtworzyć komendami z ADR 1003 §Odtworzenie.
2. Naprawić kompilację EditMode na main (8 plików B*Tests) — blokuje każdy batchmode Unity; potem: `pwsh scripts/import-region.ps1 -Region dk8-korycin-02` (slot heavy+unity, `-BuildTarget Android` jak Library main) → `pwsh scripts/visual-qa.ps1 -Scene World_dk8-korycin-02_High -Tier High -Lighting clear -OutputDir ...` oraz `-Lighting overcast`; obejrzeć PNG.
3. Zlecić kafel dk8-korycin-03 (ADR 1004) — kolejka; po jego buildzie porównać szew N po obu stronach.
