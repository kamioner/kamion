# Bagnówka — tile-bialystok-bagnowka-s25, ADR 0368

Wynik offline z wyjątkami. Trasa wyeksportowana. Odbiór przejazdu wymaga integracji południowego szwu. Bez push i bez zmian na main.

## Dane i odtworzenie

Przed wznowieniem istniały prywatny staging i wynik build_region bez świata. Po git merge main zachowano oba zestawy wpisów STATUS.md. Ingest i indeksy od lidera. Kontrola 12 wejść 478873866 B. Z worktree, przez wskazany scripts/cli-jobs/wgpy.cmd, KAMION_OFFLINE=1.

    pwsh -NoProfile -File artifacts/codex-bialystok-prep-s25/stage-tile.ps1 -Region bialystok-bagnowka -Root $PWD -CheckOnly
    wgpy.cmd -B tools/worldgen/build_region.py --region bialystok-bagnowka --offline-index
    pwsh artifacts/bialystok-bagnowka/run-offline.ps1 World
    pwsh artifacts/bialystok-bagnowka/run-offline.ps1 QA
    wgpy.cmd -B artifacts/bialystok-bagnowka/measure.py
    wgpy.cmd -B artifacts/bialystok-bagnowka/probe.py --tiles bialystok-bagnowka --out artifacts/bialystok-bagnowka/probe.json

World i QA rezerwują i zwalniają heavy. build_region 232,35 s, kontrola 6,44 s, build_world 2822,95 s, eksport 12,07 s. Polecenia i czasy QA w logach. SHA256.txt obejmuje 278 plików regionu i produktów lokalnych. Data/raw/derived/bialystok-bagnowka w tym worktree poza Git, 255 plików, 1 256 680 304 B.

- Data/Regions/bialystok-bagnowka zawiera ustawienia, graf 458 krawędzi, 1839 budynków, teren, ortho, manifest, overrides, punkty QA, trasę, ograniczenia i 10 plików generated. Dodano manifest far-field w Data/SourceManifests oraz KRTG i meta w CabDisplay/Nav, ADR 0368, STATUS.md i dowody.
- EPSG:2180 [781067,595199,783115,597247], Z kotwicy 153,1 m PL-EVRF2007-NH. Pin wave-offline-nmt-bialystok-bagnowka. R16 2049² i orto 8192² bez luk, SHA zgodne z terrain.json i ortho.json.
- Chunks High 0 → 64 (775 570 216 B), Low 0 → 64 (389 476 052 B). 13 niezerowych estymacji, maks. High 1 685 570, Low 528 475, zero ponad 2 mln i 600 tys. (ADR 0327, docs/06). Cztery place cameras dały zera, wymagają kontroli w Unity.
- Trasa S → W od Brzechwy przez rondo Pasławskiego do Chełmońskiego, 11 węzłów, graf 527,849 m, eksport 528,07 m / 265 punktów. OSM 0 relacji ograniczeń. Oś łuku R 12,85 m, wlot jednokierunkowy 40 km/h. Działka, dopuszczenie HGV, obwiednia skrętu UNVERIFIED. Dane w osm-current-ways.json i ADR.

## Bramki i wyjątki

- Cztery moduły pytest 75 passed, 2 skipped, 91,25 s. Brak bazowych instancji world_v31 i chunków hero_bridge. Pełny tests/gis pozostaje do uruchomienia na izolowanej kopii wszystkich regionów, bo może zapisywać inne kafle.
- qa_report, junction_topview, route_obstacles i seams Wygoda kod 0. Brak kolizji i przeszkód wizualnych w obwiedni QA. Jedyna próbka bez nawierzchni to punkt 0 lokalnie (-521,160, -1024,048), 0,048 m poza S. Sprawdzić po dołączeniu Pieczurek. Road consistency poza trasą 31 lane_blind_end i 2 obstacle_in_lane. Na trasie 0.
- edge_closures_check kod 1 przed ResolveClosures. Cztery pary do sprawdzenia po uruchomieniu, N 207883131/210356572, W 210081055/299845285, S 532791883/542953703 i 542953705/623065485. Szczegóły edge-closures.log. Nie zmieniano ręcznie siatek.
- boundary.txt podaje N 14, E 5, S 13, W 23. Tylko Wygoda miała graf. 23 drogi, 0 FAIL, 3 wiersze PRZEJŚCIE dla 207654824 i 926385524. Chełmońskiego szerokość 7,5 m po obu stronach, różnica osi 0 m, Z po stronie sąsiada niedostępne.
- Obejrzano cztery porównania orto–GLB i PNG alignment. Na W widoczna zgodność kierunku osi i przejścia, automat zgłasza medianę +8,94 m (IQR 3,53), do weryfikacji przed korektą. Na rondzie zbliżony środek wyspy, uproszczone separatory wlotów, południe urwane na granicy. E droga lokalna wzdłuż skraju drzew, brak głównego przedłużenia Brzechwy. N poprzeczna droga w GLB słabo potwierdzona na polu na ortofoto. Nie potwierdzono przejazdu ciężarówki.

## Lider

Zintegrować region_menu, region_catalog, build_regions, route_links i tile_graph. Powtórzyć seams.py z bialystok-pieczurki, bialystok-bagnowka-sowlany oraz dw676-suprasl-02 po udostępnieniu grafów. Najpierw sprawdzić wlot Brzechwy i oba przecięcia ronda. Import Win64, PHONE_RUN przed startem, przejazd oraz VQA High clear/overcast po integracji pozostają do odbioru. Brak sceny bazowej do porównania przed.
