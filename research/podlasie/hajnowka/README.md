# Hajnówka · centrum i przemysł

![Mapa OSM z punktami zleceń](mapa.png)

## Przebieg w grze

Dane © [współtwórcy OpenStreetMap](https://www.openstreetmap.org/copyright), ODbL, podlaskie-261108.osm.pbf. Szkic północą do góry. Punkty A–E oznaczają pierwszy węzeł obrysu adresowego lub przemysłowego, nie bramę. Mapa pomija część dróg wewnętrznych. To materiał do projektu gry, bez weryfikacji terenowej.

- DW685 od Narwi prowadzi Białostocką, Sportową przez rondo Mirona Chodakowskiego, następnie Bielską i 3 Maja przez rondo Jana Pawła II, dalej Piłsudskiego i Warszawską ku Kleszczelom. Z północy do A i B kończyć kurs przed śródmieściem.
- DW689 z Bielska Podlaskiego prowadzi Bielską i 3 Maja na Białowieżę. Fiolet na mapie oznacza wspólne ref=685;689. Nie utożsamiać ul. Białowieskiej z całym wylotem DW689. W miejskim wyciągu brak odcinka DK z numerem w ref.
- Bielsk → Kleszczele lub mleczarnia C — zalecany wariant symulacji przez Górną i Wrzosową do Warszawskiej. [Powiat opisuje funkcję obwodnicy](https://samorzad.gov.pl/web/powiat-hajnowski/wojewoda-podlaski-jacek-brzozowski-z-wizyta-w-powiecie-hajnowskim). To łącznik południowo-zachodni, bez pełnego obejścia na Białowieżę. Na Górnej przeplatać wjazdy do zakładów z posesjami. Dla E sprawdzić ostatni skręt z 3 Maja w rejon Armii Krajowej, dla D rozpatrzyć dojazd Białowieską. Przejezdność tych wariantów zestawem UNVERIFIED.

## Ograniczenia i punkty kontrolne

Przeszukanie węzłów i dróg po prefiksach maxweight, maxheight, hgv w oknie 23.48–23.65 E, 52.69–52.79 N (pierwszy węzeł drogi w oknie, bez relacji). Wycinek zawiera cztery trafienia i zero liczbowych limitów wysokości i masy. Brak danych nie daje zgody na przejazd.

| OSM | Tag | Reguła dla gry |
|---|---|---|
| [Zina 46836761](https://www.openstreetmap.org/way/46836761) | hgv=no, oneway=yes | Wykluczyć ten odcinek z tras HGV. Nie rozszerzać zakazu na całą ulicę. |
| [Bielska 145305897](https://www.openstreetmap.org/way/145305897) | maxheight:signed=no | Pod [wiaduktem LK31](https://www.openstreetmap.org/way/174286629) zachować osobne poziomy. Skrajnia UNVERIFIED. |
| [Bielska 174286622](https://www.openstreetmap.org/way/174286622) | maxweight:signed=no | Osobny most drogowy obok wiaduktu. Nośność UNVERIFIED. |
| [Dojazd 187018503](https://www.openstreetmap.org/way/187018503) | maxheight:signed=no | Nie przypisywać limitu całej drodze wojewódzkiej. |

Stacje P od północy [1410821733](https://www.openstreetmap.org/node/1410821733), [1410821711](https://www.openstreetmap.org/node/1410821711), [295552954](https://www.openstreetmap.org/node/295552954). Przed dodaniem postoju sprawdzić promienie, wiatę i wydzielone miejsca. Fot. 083 pokazuje rondo przy stacji, 041 parking aut, 101 dworzec autobusowy, 105 most LK52. Żadna z nich nie dokumentuje bazy TIR ani wiaduktu na Bielskiej.

## Typologia

[CSV](typologia.csv) odpowiada klasom opisowym z [WORLD_GENERATION](../../../docs/WORLD_GENERATION.md). To tabela badawcza do mapowania przez BDOT10k, poza konfiguracją runtime. Dla obrysów z pierwszym punktem w 23.555–23.610 E i 52.721–52.760 N pole osm_count liczy dokładne pary building i building:levels bez height. Wybrane kombinacje nie są udziałami całego miasta. Wysokości całkowite w metrach, dachy i palety są WORKING_VALUE. Pierwszeństwo mają LoD2 i pomiar. Numery zdjęć wskazują motyw, bez przypisania zdjęcia do konkretnego obrysu. Puste pole oznacza wariant bez lokalnego kadru.

Na 3 Maja zestawić rytm koron i przejść (025) z płytkimi wnękami elewacji urzędu (106). Zachować zieleń na rondach (082, 085) i zużycie blachy (031). Dla starej octowni (052), łącznika hal (063) i świątyń (085, 096) przygotować indywidualne bryły po pomiarze. Nie powielać wież jako losowych hal. Odstępstwa zapisać jako authored_overrides.

## Pochodzenie

[attribution.csv](attribution.csv) zawiera autorów, tytuły, licencje, adresy stron i miniatur Commons oraz SHA-256. Pliki JPEG to niezmienione odpowiedzi serwera miniatur, metadane przetworzono przez tools/refs/open_sources.py. Zdjęcia z różnych lat służą wyłącznie do analizy. Nie kopiować szyldów, logo ani historycznego oznakowania do gry. Mapę odtwarza z katalogu repozytorium polecenie poniżej (Windows, Arial).

    cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd research/podlasie/hajnowka/mapa.py
