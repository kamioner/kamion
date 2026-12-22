# WYNIKI — mistral-licencje-zasobow-s25 (2026-12-22)

Gałąź: `mistral-licencje-zasobow-s25` (worktree `mistral-licencje-zasobow-s25`). Bez Unity, bez `build_world`, bez zmian `ProjectSettings/`, `Packages/`, `.asmdef`, `HANDOVER.md`.

## Zakres i metoda

Porównanie śledzonych zasobów (modele, tekstury, dźwięki, fonty) w `art-source/` i `game/Assets` z `docs/LICENSES.md`, używając istniejącego audytu `tools/licenses/audit.py` (reguła: `git ls-files`, rozszerzenia zasobów, pominięcie segmentów `generated`/`_Generated`). Dowody z historii git: `git log --diff-filter=A/D` per plik i `git log -S` dla sekcji LICENSES.md.

Audyt na gałęzi: **6867 zasobów** repo, **6237 covered / 630 unverified / 0 suspicious** — wszystkie 630 `unverified` leżą w `research/` (poza zakresem zadania; to pakiety referencyjne z manifestami per pakiet). W zakresie `art-source` + `game/Assets`: **728 zasobów** (458 tekstur/obrazów, 212 audio, 56 modeli, 2 fonty), **0 unverified, 0 suspicious** — przed i po zmianie.

## Lista różnic (przed zmianą)

### 1. Brak wpisu (unverified) w zakresie art-source/game/Assets
**0 plików.** Wszystkie 728 miały wpis — ale 41 z nich było pokrytych wyłącznie przypadkowym tokenem `art-source/` (wystąpienie w prozie wiersza `research-codex-refs-s21`, LICENSES.md:1371), czyli bez rzeczywistego wiersza licencyjnego → kategoria „licencja niejasna”:

- 16 GLB landmarków hero, dodane 2026-12-01 commitami `d61902bf80` (goniadz), `0b186e2228` (grajewo ×3), `0928857292` (korycin ×2), `38863a0b0c` (radule), `8c9576d514` (suchowola ×2), `ccbe516399` (suprasl ×7) — żaden z tych commitów nie zaktualizował wzorców w LICENSES.md (sekcje prozą „Kościół w Radulach…” itd. dodały inne commity, np. `06ea586fb9`, ale bez wzorców ścieżek dla plików .glb).
- 24 GLB zestawu wsi `art-source/world/podlasie/*/*.glb`, dodane 2026-12-15 commitami `287fa33c75`, `a3410be26f`, `497f621294`, `76b32f7de3`, `1c53cbd4ce` — `git log -S 'art-source/world/podlasie' -- docs/LICENSES.md` = pusto: nigdy nie było wpisu.
- `art-source/world/textures/verge_tufts.png`, dodany `bcb6b7c0b9` (2026-11-21, „we wspólnej bibliotece”); istniejący wiersz `world-verge-flora-0324` wskazywał tylko `<tekstury regionu>/verge_tufts.png` (poza gitem).

### 2. Wpis bez pliku (stale wpisy) w zakresie art-source/game/Assets
**0.** Usunięte w historii pliki zasobów (`SM_CabInterior_LOD0.fbx`, `forest_edge_*_haze*.png` ×6 — commit `8db8550f55`, `impostor_tree_*young_1*.png` ×4, `game/Assets/TutorialInfo/Icons/URP.png` — commit `f67409c6fa`) są nadal pokryte wildcardami aktualnych plików; żaden wpis nie wskazywał wyłącznie na usunięty plik. Dla kompletności (poza zakresem, celowe przykłady bez pliku): `LegacyRuntime.ttf` (wbudowany zasób Unity), `far_field.glb`/`far_field.low.glb` (poza gitem), nazwy zdjęć z `Data/photos/` (poza gitem), `GPS_Bxx_ii.wav` i wzorce `game/Assets/_Project/Audio/Generated/Clips/...` (katalog `Generated` wyłączony z audytu), `impostor_tree_oak_{0,1}[_n].png` (notacja przykładowa; rzeczywiste pliki pokryte przez `impostor_*.png`).

### 3. Licencja niejasna
- 41 plików z pkt 1 (catch-all) — **uzupełnione** (patrz niżej).
- ElevenLabs: Service-Specific Terms SFX (`R-P1-4`, 89 klipów `game/Assets/_Project/Audio/ElevenLabs/Clips/**`) i TTS/Voice Design (`R-P0-2` część audio, 100 klipów GPS) — `UNVERIFIED`, już udokumentowane jako blokery w sekcji „Audyt W-08”; nie zmieniane (brak dowodu w repo).
- Fonty `Inter-Regular.otf` / `Inter-SemiBold.otf` — już OK: SIL OFL 1.1 z SHA-256 i `Inter-OFL.txt` obok (wiersze `font-inter-ui`, `font-inter-semibold`).

## Co uzupełniono (tylko źródła jednoznacznie udokumentowane w repo)

Nowa sekcja w `docs/LICENSES.md` („Landmarki hero (2026-12-01), zestaw wsi Podlasia (2026-12-15) i atlas pobocza — wpisy wzorcowe”), 3 wiersze:

| ID | Wzorzec | Udokumentowane źródło |
|---|---|---|
| `landmarks-hero-2026-12-01` | `art-source/world/landmarks/{goniadz_church,grajewo_church,grajewo_belfry,grajewo_square,korycin_church,korycin_belfry,radule_church,suchowola_church,suchowola_papal_arch,suprasl_church,suprasl_gate,suprasl_north,suprasl_palace,suprasl_sw,suprasl_theologian,suprasl_west}/*.glb` | generatory `tools/blender/world/landmarks/make_*.py` (geometria z kodu; `make_suprasl.py` eksportuje wszystkie 7 części monasteru z `survey.json`), rejestry `art-source/world/landmarks/<id>/REFERENCJE.md`, sekcje prozą w LICENSES.md. Licencja: własna geometria + BDOT10k GUGiK (otwarte, art. 40a) + LoD1/LoD2 CC BY 4.0 + OSM ODbL 1.0 (`LEGAL_REVIEW_REQUIRED` jak graf dróg); zdjęcia tylko referencja |
| `podlasie-village-kit-2026-12-15` | `art-source/world/podlasie/*/*.glb` | `art-source/world/podlasie/bake.py` (prymitywy + kolor wierzchołków; `*_meta.json`: „original procedural”), `typology.json` (BDOT10k `OT_BUBD_A` GUGiK; research `research/podlasie/wies/` tylko wzór, licencje w `attribution.csv`), `artifacts/codex-gpu-bake-wies-s25/WYNIKI.md` („autorskie proceduralne, bez pobrań”; wymiary/paleta WORKING_VALUE). Licencja: własna + BDOT10k jako liczby; żaden piksel zdjęć |
| `world-verge-tufts-shared-lib` | `art-source/world/textures/verge_tufts.png` | ten sam generator co `world-verge-flora-0324` (`verge_flora.py`, proceduralny, bez zdjęć); kopia w bibliotece od `bcb6b7c0b9` |

Nic nie zgadywano: zasoby bez udokumentowanego źródła nie dostały wpisu (zostają `UNVERIFIED` w audycie tam, gdzie dotyczy).

## Liczby przed → po

| Metryka | Przed | Po |
|---|---|---|
| Audyt repo (total/covered/unverified/suspicious) | 6867 / 6237 / 630 / 0 | 6867 / 6237 / 630 / 0 (630 = wyłącznie `research/`, poza zakresem) |
| Zakres art-source+game: zasobów | 728 | 728 |
| Zakres: unverified | 0 | 0 |
| Zakres: pokryte **wyłącznie** catch-allem `art-source/`/`game/` | **41** | **0** |

Dowody: `audit-raw.json` (przed), `audit-po.json` (po), `audit-summary.json`, `tylko-catchall.txt`, `analiza-wstepna.txt` w `artifacts/mistral-licencje-zasobow-s25/` (worktree + kopia w głównym `artifacts/`).

## Testy

- `tools/licenses/tests`: **117 passed, 2 failed** — oba failure pre-existing i niezależne od zmiany: (1) `test_all_tracked_assets_covered_in_licenses_md` — 630 `unverified` w `research/` (przed zmianą też 630; zakres zadania to art-source/game); (2) `test_stage_sources` — dryf `docs/LICENSES-ETAPY.md` vs manifesty `wave-offline-orto-s8-zambrow-*` (pliki nietknięte przeze mnie; `git status` = tylko `docs/LICENSES.md`).
- Budżety GIS: `test_budget_0221.py`, `test_typology_0238.py`, `test_world_v31.py`, `test_hero_bridge.py` — **77/77 passed** (103 s).

## Czego nie zrobiono

- Nie ruszano `research/` (630 unverified — osobne zadanie: wzorce per pakiet z manifestów), nie ruszano `HANDOVER.md`, `ProjectSettings/`, `Packages/`, `.asmdef`, bez Unity/`build_world`, bez visual-qa (zadanie dokumentacyjne, bez zmian w grze).
- Nie zamykano blokerów R-P0-2/R-P1-4 (ElevenLabs SST) — brak dowodu w repo, zostają `UNVERIFIED`.
- Nie naprawiano dryfu `LICENSES-ETAPY.md` (test_stage_sources) — poza zakresem.

## Następny krok dla lidera

1. Scalić gałąź `mistral-licencje-zasobow-s25` (jeden commit: `docs/LICENSES.md` + dowody w `artifacts/mistral-licencje-zasobow-s25/`).
2. Opcjonalnie zlecić osobne zadania: wzorce LICENSES.md dla 630 plików w `research/` (dane już w manifestach pakietów) oraz regenerację `docs/LICENSES-ETAPY.md` (`uv run --no-project python tools/licenses/stage_sources.py`) po rozstrzygnięciu dryfu `wave-offline-orto-s8-zambrow-*`.
