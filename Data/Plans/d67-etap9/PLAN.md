# Etap 9 · DK19 Wasilków – Czarna Białostocka – Sokółka

Fala 27 obejmuje obecną DK19 w przypiętym PBF `podlaskie-261108.osm.pbf`. Pomiary osi wynoszą 32 284,089 m w stronę Sokółki i 32 274,932 m w powrocie. Pomiar zaczyna się na DK19 w kotwicy `dk8-wasilkow-03` i kończy na Grodzieńskiej. Punkty pochodzą z [propozycji](../d67-etap7-propozycje/PROPOZYCJE.md), a siatka 2048 m z [ADR 0203](../../../docs/adr/0203-trasa-bialystok-knyszyn-plan-kafli-i-kafel-maczka.md). Dane OSM © OpenStreetMap contributors, ODbL 1.0.

## Kafle i dojazd

- [Kolejka](queue.csv) zawiera `dk19-sokolka-01…21`. Kotwica jest w `d67-full`. [Obwiednie](obwiednie.csv) podają bbox i pierścień ±4200 m każdego regionu. Łącznie 22 komórki, po 22 wizyty w każdą stronę, bez powtórnej wizyty w jednym przejeździe.
- Pilotaż to `01–03` z kotwicą. Po odbiorze pilota kolejka przechodzi przez Czarną Białostocką w `09`, Sokołdę w `13`, Kamionkę w `15` i kończy się w Sokółce w `21`. Etykiety `02`, `18` i `20` wyłączają samodzielny start według progu 450 m z ADR 0231. Pomiar w obu kierunkach wynosi odpowiednio 291,38/269,34 m, 199,71/199,71 m i 99,05/99,05 m.
- Wschodni węzeł kotwicy `Bw703484277:2181277825-9429481778:0e` leży 0,000021 m od przecięcia osi. Zapisany R16 zgodny z SHA-256 ma 0 brakujących próbek, a rzędna gruntu na szwie wynosi 123,323 m. Drugie cięcie, ul. Spacerowa (way `305194000`), leży 300,992 m na południe od portalu DK19.
- Porównanie całej krawędzi wschodniej kotwicy z NMT kafla `01` dało 2049 wspólnych próbek, 0 NoData i maks. różnicę 0,267 mm. W punkcie DK19 różnica wynosi −0,105 mm. Wynik dotyczy surowego gruntu. Przy odbiorze trzeba porównać docelowe rzędne jezdni po wpasowaniu.
- [Przejazd](przejazd.csv) dokumentuje oś propozycji. [Szkic linków](route_links.WORKING_VALUE.yaml) prowadzi dalej przez rozdział DK8/DK19 w kotwicy aż do południowej granicy z `dk8-wasilkow-02`. Zapisany graf dał 3110,717 m od portalu DK8 do szwu z `01` i 3740,878 m w drugą stronę. Przejazdy przez węzeł `1154987355` są zgodne odpowiednio z relacjami OSM `3598661` i `9256199`. Oba korytarze mają odrębne listy `paths`. Po eksporcie linii jazdy trzeba dopasować portale na obu kierunkach DK8 i zachować dotychczasową trasę DK8 w katalogu.

## Szwy, wiadukt, tory

- **Zapory kotwicy (B-213).** Way `703484277` jest portalem obu kierunków korytarza DK19, a way `305194000` jest lokalnym szwem Spacerowej. Obie drogi mają ciąg dalszy po tym samym way OSM w `dk19-sokolka-01`. [Tabela zapór](zapory-kotwicy.csv) podaje oczekiwane stany dla obu cięć. Zapory stoją przed dołączeniem i w trakcie aktywacji sąsiada, obie znikają przy dwóch kaflach `Ready` i wracają przed wyładowaniem sąsiada.
- **Bramka pilota `dk8-wasilkow-03→01`.** Próba `tests/gis/test_d67_etap9.py` porównuje graf kotwicy z tymczasowym grafem `01` wyciętym w pamięci z przypiętego PBF. Przed odbiorem pilota powtórzyć parowanie na finalnych eksportach i sprawdzić nawierzchnię, kolizję i widoczność zapór po obu stronach w Unity. `WorldStreamer.RefreshEdges` otwiera cały bok E/W po gotowości sąsiada. Jeśli finalny eksport zgubi któreś połączenie, wstrzymać odbiór i przywrócić ciągłość albo wdrożyć selekcję zapór per wylot przed otwarciem szwu.
- [Szwy](szwy.csv) zapisują 21 przejść. Dwie jezdnie przecinają `01→02` w rozstawie 13,591 m i `02→03` w rozstawie 17,311 m. Każdy punkt ma własną oś w CSV i w linkach jazdy. Na `15→16` kąt osi od normalnej wynosi 66,11°. Na `19→20` i `20→21` przecięcia leżą 72,335 i 67,670 m od narożnika. Obejrzeć także pobocze, zapory i styki drogi poza osią.
- **Bramka pilota `02→03`.** Way `269075493` ma 32,431 m, a szew rozcina go 5,251 m od początku i 27,180 m od końca fragmentu w pomiarze OSM. Oś powrotu przecina ten sam bok obok wiaduktu. Przy zachowaniu pełnych boków siatki generator buduje podpory na końcach rozciętych odcinków. Przed przyjęciem pilota obejrzeć spód obiektu, oba przyczółki, dylatację, skrajnię, kolizję i przejście z 2 do 3 pasów. Jeśli powstaje dodatkowy przyczółek na granicy, trzeba usunąć podporę na cięciu i zapewnić wspólny profil pomostu z obu stron przed rozszerzeniem fali. Poprawkę udokumentować testem i ujęciami Low/High. Geometria po generacji pozostaje `UNVERIFIED`.
- [Mosty](mosty.csv) podają siedem odcinków z tagiem OSM w kierunku Sokółki. Woda jest włączona w nowych `13`, `15` i `21` według ADR 0210. Most nad Czarną należy do kotwicy. Dren w `01` wymaga kontroli przekroju i przepustu przy odbiorze. [Przejazdy kolejowe](kolej.csv) obejmują trzy węzły na osi. Dwa bliskie węzły w `21` dzieli ok. 6,3 m wzdłuż drogi. Etap torów jest włączony w `09` i `21`. Zweryfikować podsypkę, profil jezdni i oba kierunki przejazdu zestawem.
- [HGV](hgv.csv) odnotowuje, co wynika z tagów w PBF. Wybór bramy, tor zestawu i obciążenie obiektów pozostają `UNVERIFIED`. W rejonie budowy S19 porównać zmiany osi i organizację ruchu z rokiem danych. [GDDKiA, odcinek Czarna Białostocka – Białystok Północ](https://www.gov.pl/web/gddkia/s19-czarna-bialostocka---bialystok-polnoc)

## Dane i kolejność wykonania

- [Arkusze](arkusze.csv) obejmują rdzeń i margines 32 m (`WORKING_VALUE`). Przypięto 41 arkuszy NMT 1 m EVRF2007 z 2025 r. jak w kotwicy oraz 41 arkuszy ortofoto RGB 0,25 m z 2024 r. [Pokrycie](pokrycie.csv) rozróżnia pomiar powierzchni z indeksu WFS i rzeczywiste maski. [Cache](cache.csv) wiąże pliki z manifestem, ścieżką i SHA-256.
- [Paczki powiatowe](paczki-powiatowe.csv) obejmują BDOT10k GPKG, LoD1 2024 i LoD2 2017 z 2002, 2011 oraz 2061. Powiat 2061 dotyczy pierścieni kotwicy i pobliskich kafli. Przy Sokółce pierścień przekracza dawną granicę PRG na E 800000. Obszar uzupełnia oficjalny WFS PRG z własnym manifestem, zachowując istniejący wycinek dla pozostałych fal. Zasięg OSM rozszerzono na wschód do 23,65°E, z kluczem cache zależnym od bbox.
- [Procedura fali 27](../../../artifacts/regen-wave-27-s25/README.md) prowadzi od preflightu przez pilotaż do odbioru High clear i overcast, kontroli nawigacji, szwów i budżetów. Przy wprowadzaniu ręcznych korekt zapisać je jako `authored_overrides`.

## Odtworzenie planu

Użyj wyniku `routes.DK19N` z `osm-pomiar.json`, wygenerowanego przez [pomiar propozycji](../d67-etap7-propozycje/pomiar.py). Wyodrębniony obiekt jest w katalogu dowodów zadania jako `osm-pomiar.json`.

```powershell
$wgpy = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
$d = 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-etap9-plan-s25'
& $wgpy Data/Plans/d67-etap9/plan.py $d
& $wgpy -m tools.worldgen.navgraph.build_stage_restrictions --pbf Data/raw/osm/podlaskie-261108.osm.pbf --stages 9
& $wgpy Data/Plans/d67-etap9/pozyskaj.py $d
& $wgpy -m tools.worldgen.wave_inputs Data/Plans/d67-etap9 --write
& $wgpy Data/Plans/d67-etap9/kotwica.py $d --z-cache
& $wgpy Data/Plans/d67-etap9/mapa.py $d --ortofoto
```
