# Dojlidy Górne — kafel 10, ADR 0370

**Wynik offline do integracji.** Trasa z zachodu na południe wyeksportowana. Odbiór grywalności i pełna bramka GIS pozostają otwarte. Gałąź tile-bialystok-dojlidy-gorne-s25, scalenie main c66324cee w 04c25920a. Wznowienie korzysta z ostatniego buildu P2.5 sprzed scalenia. Po scaleniu sprawdzono wejścia, produkty, testy budżetowe, wybrane testy integracji i szwy.

## Dostawa

W Data/Regions/bialystok-dojlidy-gorne jest 13 plików obejmujących konfigurację, źródła, manifest, graf, budynki, opis orto i terenu, oba pliki trasy, ograniczenia skrętów, kamery, punkty QA i regułę dachów. Ponadto trzy JSON w Data/SourceManifests, ADR 0370, STATUS.md i niniejsze dowody. Zgodnie z zakazem zapisu do docelowych derived i generated produkty pozostały w prywatnym stagingu tego worktree. Przed usunięciem worktree lider musi odebrać:

- staging/Data/raw/derived/bialystok-dojlidy-gorne/ z rastrami, światem i instancjami, poza Git.
- staging/Data/Regions/bialystok-dojlidy-gorne/generated/ z raportami i manifestem. Kopia w [produkty](produkty/). Przy integracji umieścić w odpowiadającym katalogu regionu.

[Preflight](resume.log) obejmuje 15 plików, 596 839 333 B. [Weryfikacja SHA-256](verified.json) potwierdziła bbox EPSG:2180 [781067,587007,783115,589055], kotwicę [782091,588031,152.66], NMT 2025 EVRF2007-NH 2049² (8 396 802 B), orto 2024 8192² (17 252 101 B), manifesty i 192 pliki chunków. 376 węzłów, 395 krawędzi, 1581 budynków.

| Pomiar | Pierwszy build | P2.5 |
|---|---:|---:|
| High, 64 GLB, B | 805 438 308 | 806 627 564 |
| Low, 64 GLB, B | 431 205 960 | 431 454 372 |
| build_world, s | 2325,87 | 2562,95 |
| Kolizje na trasie | 0 | 0 |

[Przed](sha256-world.txt) i [po](sha256-world2.txt). 64 pliki instancji po zmianie zajmują 13 592 979 B. W 14 kadrach [estymacji](produkty/streetscape_qa.json) maksima High/Low na Brzoskwiniowej przy Dojlidach Górnych to 1 541 465 / 581 271 trójkątów. Zero przekroczeń progów city_dense 3 600 000 / 1 550 000 według test_city_budget_s25.py. Pomiar w playerze oczekuje.

## Przejazd i szwy

[Graf](graph-audit.json) prowadzi od Mickiewicza przez 21 węzłów do Białostockiej na południu, 1476,22 m. [Eksport](export2.log) dał 739 punktów. [Kontrola](locate2.log) wykazała 0 kolizji i 0 przeszkód wizualnych. Próbki 0, 1 i 738 bez nawierzchni leżą poza granicami lokalnymi ±1024 m. Wymagają kontroli z załadowanymi sąsiadami. [Poza trasą](produkty/road_consistency_qa.json) pozostało 13 ślepych zakończeń pasów i 2 przeszkody. [Model zapór](closures.log) zwrócił kod 1 dla dwóch par S i E przed ResolveClosures. Obie oznaczono jako przycinane. Wymagają kontroli runtime.

[Aktualny pomiar par](pairs.md) zastępuje wcześniejszy opis dostępności sąsiadów w szwy.md. W 179,13 s zbadano N 7, E 5, S 13, W 5 dróg. Zero FAIL i UWAGA. Przejścia ADR 0275 na 538815014, 208415200 i 926385511. Białostocka 256316807 pokrywa się w XY (781711,55 / 587007). Izabelin i Solniczki bez roads_qa drugiej strony. Niweleta GLB, pobocza i przejazd w obu kierunkach UNVERIFIED.

Obejrzano [GIS](gis.png) i [osiem porównań orto–GLB](kontakt2.jpg). Widoczny krzyż Brzoskwiniowej z Dojlidami Górnymi i wlot Brzoskwiniowej w Mickiewicza. Na zachodzie drzewa zasłaniają część jezdni, a przy Olmonckiej model pokazuje dodatkowe drogi dojazdowe. Bez ręcznego przesuwania osi. Źródła drogowe wymienia ADR 0370. Oznakowanie, legalność dla konkretnej masy, promień zestawu, wjazd i działka UNVERIFIED.

## Testy i przekazanie

- [Cztery pliki budżetowe po scaleniu](budget-main.log) dały 77 passed w 135,17 s.
- [Pełny GIS przed scaleniem](gis-final.log) w prywatnej kopii dał 4998 passed, 28 failed, 170 skipped, 1 xfailed w 5539,53 s. [Powtórka 28 przypadków po P2.5](repeat.log) dała 3 passed i 25 failed. Lista identyfikatorów na końcu logu obejmuje katalog, graf, budżety innych regionów, dane dróg i kolei, materiały oraz wave. Nie ustalono niezależnej bazy dla wszystkich 25. Nie powtarzano całego GIS po scaleniu.
- [Cztery kontrole integracyjne po scaleniu](catalog-main.log) dały 1 passed i 3 failed. Kontrola eksportera katalogu przeszła. Brakuje m.in. naszego ID w katalogu tras, zbiory katalogu i raportów generated są różne, test dachów zatrzymał się na bialystok-bacieczki-dobrzyniewo. Nasze overrides włącza roof_weathering.
- [Polecenia](POLECENIA.md) i [czasy](times.log). Przy wznowieniu z katalogu worktree użyto wgpy.cmd, zmiennej PYTHONIOENCODING=utf-8 oraz poleceń poniżej. Do prywatnego stagingu wczytano cztery katalogi sąsiadów z aktualnej gałęzi.

~~~powershell
$rid='bialystok-dojlidy-gorne'
$a="artifacts/$rid"
$wg='C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
& $wg -B "$a/verify-products.py" "$a/staging" "$a/verified.json" --world
& $wg -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
& $wg -B "$a/staging/tools/worldgen/qa/seams.py" --tiles "$rid,bialystok-dojlidy-kolonia,bialystok-dojlidy-zabludowska,bialystok-dojlidy-izabelin,bialystok-dojlidy-solniczki" --json "$a/pairs.json" --md "$a/pairs.md"
~~~

**Lider** odbiera staging, dodaje pozycję Białystok – Dojlidy Górne do region_menu, region_catalog i build_regions, integruje route_links oraz tile_graph z czterema sąsiadami i ponawia GIS. Następnie pod slotem heavy po sprawdzeniu PHONE_RUN wykonuje import Win64, VQA High clear i overcast oraz przejazd przez szwy. Brak bazowej sceny nowego kafla i dowodu Unity przed/po. Priorytetem jest wyjazd na Solniczki i kontrola zapór S/E.
