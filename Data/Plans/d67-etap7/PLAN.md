# Etap 7 · S8 Białystok Zachód – S19 Dobrzyniewo – DK65 Krynice

Fala 25 łączy S8 z DK65 przez odcinek S19 otwarty 20.10.2026. Ślad po osiach OSM ma **13,340 km w stronę Krynic i 12,795 km w stronę S8**. Przejazd w stronę Krynic ma o 75,61 m mniej niż [szkic](../d67-etap7-propozycje/PROPOZYCJE.md). Na węźle Choroszcz prowadzi jezdnią główną S8, ponieważ relacja OSM 12093940 dopuszcza z drogi 183639800 ruch przez 223394827, a szkic skręcał w 183639804. GDDKiA podaje dla samej inwestycji 10,2 km i 11,5 t/oś. Na końcu DK65 way 208187096 ma limit 10 t/oś. Oznakowanie, pasy łącznic, nośność poszczególnych obiektów i naciski osi załadowanego zestawu mają status UNVERIFIED. [GDDKiA](https://www.gov.pl/web/gddkia-bialystok/dwie-eski-polaczone-kolo-bialegostoku) · [OSM 12093940](https://www.openstreetmap.org/relation/12093940)

## Kafle i przebieg

| Rola | Kafle |
|---|---|
| Definicje w siatce 2048 m ADR 0203 | s19-krynice-01 (−4,2) i s19-krynice-02 (−4,3) |
| Kotwice do aktualizacji grafu, terenu, nawigacji i scen | dk65-05 i dk65-06 |
| Kotwice z istniejącą geometrią śladu | s8-02, s8-01, dk65-01, dk8-s8-jeroniki i dk65-02 |

[Przejazd](przejazd.csv) ma 10 wizyt tam i 8 z powrotem. W stronę Krynic łącznica 310634007 w Jeronikach opuszcza dk65-01, przecina dk8-s8-jeroniki przez 119,50 m, po czym wraca do dk65-01. Przejścia przez y = 595199 dzieli 85,70 m. Pierwsze jest 0,73 m od węzła osi. Krótka wizyta służy wyłącznie do streamingu w ramach tej trasy. Odbierać oba przecięcia z sąsiednimi kaflami wczytanymi jednocześnie. W drodze powrotnej łącznica 1557429213 prowadzi od razu z dk65-01 do s8-01.

[Szwy](szwy.csv) zapisują 9 przejść tam i 7 w powrocie, oba punkty na wspólnych bokach i punkt właściwej jezdni dla danego kierunku. Najbliższe przecięcie do narożnika ma zapas 107,12 m. W stronę Krynic zmierzono 10 tagowanych odcinków mostowych. Żaden oznaczony most w żadnym kierunku nie leży na szwie. Odbiór obejmuje mosty nad Białą (82,43 m), Supraślą (83,06 m) i wiadukt kolejowy (41,66 m) w dk65-02. Dla pasa na szwie nowych kafli OSM podaje po trzy pasy na wlotach. Sprawdzić pasy pomocnicze, ich zanik i skrajnię z obu kierunków.

[Szkic linków](route_links.WORKING_VALUE.yaml) ma osobne `paths` dla każdej wizyty. Punkty pośrednie pochodzą z węzłów grafu leżących na zmierzonej osi. Krańce na S8 przesunęły się przy dopasowaniu osi do grafu. Pomiary 13,340/12,795 km dotyczą śladu OSM z początkowym zakresem. Po generacji `linki.py` sprawdza realne końce pasów do 2 m od siebie i regresję dawnej trasy przez Fasty. [Instrukcja fali](../../../artifacts/regen-wave-25-s25/README.md)

Na szwie s8-02 → s8-01 automatyczny wybór prawego pasa dawał rozjazd 3,75 m, ponieważ dalszy odcinek przechodzi na pas zasadniczy S8 przed zjazdem na Choroszcz. Link otrzymał `head_from` i przejście między pasami na pierwszych 60 m w s8-01 (mechanizm ADR 0292). W High sprawdzić oznakowanie poziome i tor całego zestawu na tym przejściu.

## Dobrzyniewo po otwarciu

W dk65-05 odblokowano 1151531612, 1151531613 i 1151531608. W dk65-06 odblokowano 1151531608, 1151531613, 1557884361 i 1557884362. Nadpisania placu budowy pomijają te osie. Pozostałe osie robót na północnym zachodzie dk65-06 dotyczą dalszego odcinka. Oba grafy wymagają odtworzenia razem z obiema nowymi definicjami przed siatkami oraz ponownego odbioru Ełckiej/Studziennej i DK65 przez rondo. Zmiana stanu jest zapisana w [ADR 0357](../../../docs/adr/0357-etap7-otwarcie-s19.md).

W grafie OSM przeliczonym w pamięci wariant A zachował kolejność dróg i długość osi w obu kotwicach. Zmierzono 2201,164 m w dk65-05 i 1704,163 m w dk65-06 przed i po. Bramka `linki.py` ponownie sprawdzi połączenia pasów po budowie, od dk65-04 do dk65-07. Skrypty fali przebudują także tych dwóch sąsiadów na potrzeby szwów.

## GUGiK i bramki

[Arkusze](arkusze.csv) obejmują 9/9 kafli z marginesem 32 m (WORKING_VALUE). Wybrano 17 arkuszy NMT 1 m PL-EVRF2007-NH z 25.05.2025 oraz 17 ORTO RGB 0,25 m z 27.05.2024. [Pokrycie](pokrycie.csv) ma 0 brakujących próbek NMT w rdzeniu i marginesie oraz 0 brakujących pikseli maski ORTO w rdzeniu. Zapisany stan siedmiu kotwic ma po 0 brakujących próbek NMT. Oba roczniki rastrowe pochodzą sprzed otwarcia. Szczegóły niwelety, robót ziemnych, skrajni i końców pasów podlegają odbiorowi późniejszemu. Ortofoto służy do QA i dopasowania geometrii.

[Paczki](paczki-powiatowe.csv) obejmują rdzeń i pierścień ±4200 m według PRG. BDOT10k GPKG i LoD1 2024 / LoD2 2017 z 2002 obsługują rdzenie. Powiaty 2008 i 2061 dostarczają dane do pierścienia. [Cache](cache.csv) przypina 43 unikalne pliki i **1 589 904 314 B**, w tym **2 pobrane arkusze i 78 279 434 B**. Pozostałe pliki zweryfikowano względem istniejących manifestów. Układ wysokościowy LoD2 zachowuje opis z manifestu dostawcy. Pozyskanie wykorzystuje wyłącznie oficjalny WFS i pliki GUGiK, a PBF jest przypiętą lokalną migawką OSM z 08.11.2026.

Do odbioru fali dochodzą cztery budżety GIS i High clear/overcast przed i po dla kotwic, po dla nowych scen. Obejrzeć PNG oraz przejechać zestawem w obu kierunkach, przez łącznicę w Jeronikach i starą trasę przez Fasty. Czas budowy, wydajność i przejezdność w grze pozostają UNVERIFIED.

## Odtworzenie

Z katalogu worktree w PowerShell. Dane źródłowe zostają w głównym cache przez junction.

```powershell
$wgpy = 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd'
& $wgpy Data/Plans/d67-etap7/pozyskaj.py
& $wgpy Data/Plans/d67-etap7/plan.py
& $wgpy -m tools.worldgen.wave_preflight inputs Data/Plans/d67-etap7 --tiles s19-krynice-01 s19-krynice-02 dk65-05 dk65-06
```
