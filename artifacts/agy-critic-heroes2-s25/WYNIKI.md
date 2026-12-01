# WYNIKI — `agy-critic-heroes2-s25` (krytyka wizualna hero assetów — runda 2)

- **Gałąź / worktree:** `agy-critic-heroes2-s25` (`C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agy-critic-heroes2-s25`). Bez zmian w kodzie i danych świata, bez uruchamiania Unity i `build_world`.
- **Zakres:** Oceniono nowe zestawy Korycin i Supraśl oraz zweryfikowano zamknięcie P1/P2 z rundy 1 dla Radul, mostu DW678 na Narwi, przeprawy DK65 przez Biebrzę i zespołu w Grajewie względem referencji (`agy-landmarks-etap456-s25/ref/`, `agy-hero-research-s25/ref/`, `codex-hero-raduly-s25/referencje/`) zgodnie z `docs/06_GRAFIKA_ANTI_AI_SLOP.md`.
- **Dowody:**
  - Pełny raport z tabelą werdyktów, weryfikacją R1 i listą poprawek P1–P3: `artifacts/agy-critic-heroes2-s25/CRITIC.md`.
  - Plansze porównawcze SBS (`960 px` szerokości): `artifacts/agy-critic-heroes2-s25/sbs/{sbs_korycin,sbs_suprasl,sbs_raduly_fix,sbs_narew_fix,sbs_biebrza_fix,sbs_grajewo_fix}.jpg`.
  - Kopia dowodów w katalogu głównym: `C:\Users\matma\Documents\Claude\kamion\artifacts\agy-critic-heroes2-s25\`.

## Werdykt per obiekt

- **Korycin (`codex-hero-korycin-s25`, `dk8-korycin-17`):** **PASS (warunkowy)** — bardzo dobra sylweta neogotyckich wież z ażurowymi hełmami, dzwonnicy i muru w Unity High; bez blokerów P1, ale **P2:** biały prześwit i płaski okap dachu dzwonnicy, szary zamiast ceglastego gzyms dzwonnicy, ukośny artefakt na południowo-zachodnim narożniku fasady + brak bocznych przybudówek i przypór nawy, spłaszczony szczyt między wieżami oraz placeholderowa stolarka.
- **Supraśl (`codex-hero-suprasl-s25`, `dw676-suprasl-08`):** **FAIL** — **P1:** czarne pasy z-fightingu na jezdni mostu DW676 w widoku z kabiny (`suprasl_most_cab.png`), ukośny biały artefakt siatki i przysłonięty w połowie przejazd bramy + fasetkowa kopuła bez wolut/krzyża/dzwonów, fasetkowe baszty cerkwi z gładką plastikową cegłą bez hełmów cebulastych/krzyży i bez portalu wejściowego, a także sterylne wypalone białe ściany klasztoru bez okapów i z urwaną prawą elewacją.
- **Raduły (`codex-hero-fix-raduly-s25`, `s8-09`):** **PASS (warunkowy)** — **wszystkie 4 blokery P1 z rundy 1 zamknięte** (zielony 6-ramienny wieniec latarni + szprosy, lancety na `7,30 m`, pogrubione żebra dzwonnicy i cofnięte łączniki, ciepły kremowo-ochrowy tynk + komin i okna wschodnie); do kontroli przy imporcie pełnego kafla `s8-09` styk podstawy z NMT i widoczność zza ekranów S8.
- **Most DW678 na Narwi (`codex-hero-fix-bridges-s25`, `dw678-09`):** **PASS (warunkowy)** — **oba P1 i P2 z rundy 1 zamknięte** (kompletny odbiór w Unity High `clear`/`overcast`, czytelna balustrada z rdzawobrązowym pochwytem oddzielona od ocynku W-beam, widoczna dylatacja `0,40 m` + linie krawędziowe, czyste cieniowanie pod dźwigarami i spokojne stożki); drobny P2 styku prawej ścieżki (zielony trójkąt trawy) i przerwy lewej W-beam przy wlocie do wyrównania w pełnym kaflu.
- **Przeprawa DK65 + kolej na Biebrzy (`codex-hero-fix-bridges-s25`, `dk65-grajewo-09`):** **PASS** — **wszystkie P2 z rundy 1 zamknięte** (usunięto 2 oderwane słupki na zachodnim najeździe, wygładzono chmurkowy beton, podniesiono grodzice do `0,68 m` nad wodą, przygaszono barwy i dodano linie krawędziowe).
- **Grajewo (`codex-hero-fix-bridges-s25`, `dk65-grajewo-23`):** **PASS** — **wszystkie P2 z rundy 1 zamknięte** (gładkie sfery lamp na łukowych ramionach, otwarte na wylot arkady dzwonnicy z prześwitem nieba, kamień polny w podmurówce + skrzydła bramy, cieplejszy tynk z zaciekami).

## Testy budżetowe i czego nie zrobiono

- Testy GIS przez `wgpy.cmd`:
  - `tests/gis/test_budget_0221.py` + `tests/gis/test_world_v31.py` + `tests/gis/test_hero_bridge.py`: **37 passed** (`3.32s`).
  - `tests/gis/test_typology_0238.py`: **23 passed** w trzech podzbiorach (`-k "not bialystok"` `17 passed` w `3.42s`, `test_subtype_distribution_of_the_regions` `2 passed` w `1.25s`, `test_house_triangles or test_frames_skylights` `4 passed` w `11.75s`); **4 ciężkie testy** pełnego Białegostoku (`test_triangle_budget_is_not_above_the_baseline` i `test_authored_and_untouched_buildings_are_bit_identical` dla `bialystok-dojlidy` i `bialystok-industrial-c`) pominięto ze względu na ryzyko błędu agy po zadaniach w tle (>10 s wykonania) oraz brak jakichkolwiek zmian w kodzie i danych.
- Nie zmieniano kodu generatorów, scen, `ProjectSettings/`, `Packages/`, `.asmdef` ani `Data/Regions/`; nie uruchamiano Unity ani `build_world` zgodnie z instrukcją zadania.

## Następny krok dla lidera

1. Przejrzeć `artifacts/agy-critic-heroes2-s25/CRITIC.md` oraz 6 plansz w `artifacts/agy-critic-heroes2-s25/sbs/`.
2. Zatrzymać odbiór **`codex-hero-suprasl-s25` (`dw676-suprasl-08`)** do czasu usunięcia blokerów **P1**: z-fighting na jezdni mostu (`tied_arch.py`), artefakt siatki + zablokowany przejazd + fasetkowa kopuła bramy (`make_suprasl.py`), fasetkowe baszty i brak wątku cegły/hełmów/portalu cerkwi oraz wypalone białe ściany klasztoru bez okapów.
3. Po scaleniu gałęzi **`codex-hero-fix-raduly-s25`**, **`codex-hero-fix-bridges-s25`** i **`codex-hero-korycin-s25`** można kontynuować przebudowę i odbiór kafli w Visual QA High (z listą P2 dla Korycina `make_korycin.py` oraz kontrolą styku ścieżki na zachodnim wlocie Narwi `dw678-09` i NMT pod kościołem w Radulach `s8-09`).
