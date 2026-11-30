# Etap 5 · DK8 od Katrynki do Korycina

Od zachodniego brzegu istniejącego kafla dk8-korycin-01 trasa prowadzi przez Rybniki, Przewalankę i Popiołówkę do Korycina. Pozycja miejscowości z syntezy wypada w km 25,83 (16 komórek). Przyjęty koniec w km 27,103 obejmuje jeszcze przeprawę nad Kumiałką i obie odnogi rozjazdu DW671, OSM ways 250634870 i 250634875. Ostatni punkt leży wewnątrz kafla 18. Dalsza DK8 w kierunku Augustowa pozostaje do kolejnej decyzji właściciela.

Kilometraż i geometria pochodzą z route_2180 i side_roads w artifacts/codex-road-dk8-north-s25/pomiar.json. Oś pochodzi z lokalnego OSM z 8.11.2026 (© OpenStreetMap contributors, ODbL 1.0). Kafle 02–18 odpowiadają 17 komórkom siatki ADR 0203. Ich kolejność podaje [queue.csv](queue.csv), a wejścia na wspólnych bokach [szwy.csv](szwy.csv). Współrzędne w EPSG:2180 zaokrąglono na szwach do 0,1 m, zgodnie z końcem istniejącej trasy. Definicje nie aktywują regionów w playerze.

## Szwy i etap 6

Pierwszy szew leży na way 808947563 przy E 776971,0 i N 604291,6. Oś odchyla się o 67,85° od normalnej. Pilot obejmuje kafle 02 i 03 do km 3,60. Sprawdzić ciągłość pobocza i linii, wysokość obu jezdni oraz przejazd zestawu w obu kierunkach przy załadowaniu i odłączeniu sąsiada (ADR 0224, 0275, 0319). Kafel 02 dotyka narożnika dk8-wasilkow-03, a 03 narożnika dk8-korycin-01. Przejazd prowadzi wyłącznie przez wspólne boki wymienione w tabeli.

Porównanie granic prostokątów w EPSG:2180 daje co najmniej 20 480 m między nowymi kaflami a etapem 3 DK65 N (para dk8-korycin-16 i dk65-grajewo-02). Do dw671-jasionowka-01 najmniejsza przerwa wynosi 8192 m od dk8-korycin-10. To odległości między obszarami, nie kilometraż drogi. Dla etapu 6 wyznaczyć łącznik po osi DW671 od strony Jasionówki do włączenia w Korycinie, przeciąć go tą samą siatką i wykorzystać już zajęte komórki. Sprawdzić osobno kierunki odnóg, przebieg do DK65 i rzeczywiste przecięcia boków. Bez tego brak podstaw do wpisu route_links między tymi etapami.

## Dane do zamówienia

[Arkusze](arkusze.csv) obejmują NMT 1 m PL-EVRF2007-NH i ortofoto RGB 0,25 m na rdzeń z marginesem 32 m (WORKING_VALUE). Na produkt przypadają 33 unikalne godła, w tym 31 do pozyskania. Zamawiać jednokrotnie każde godło i produkt, uzgodnić rocznik z sąsiednimi arkuszami. Przy geometrii nominalnej sprawdzić godło w skorowidzu dostawcy. [Cache](cache.csv) wiąże obecne pliki z sumami SHA-256 z manifestów. Przeliczono wszystkie sześć sum i potwierdzono zgodność. [Pokrycie](pokrycie.csv) mierzy powierzchnię przecięcia zasięgów z bbox. Maski NoData pozostają do sprawdzenia. Kafle 02 i 03 mają odpowiednio 90,72% i 42,10% NMT, 90,68% i 42,09% ortofoto. Pozostałe 15 ma 0% dla obu produktów. NMPT 1 m dla lasów, dolin i przepraw ująć w zamówieniu uzupełniającym po sprawdzeniu dostępności i rocznika.

[Paczki powiatowe](paczki-powiatowe.csv) uwzględniają rdzeń i otoczenie ±4200 m według PRG. Brakuje BDOT10k, LoD1 2024 i LoD2 2017 dla 2011 (sokólski). Dla 2002 i 2008 istnieją pliki wskazane w manifestach. Przed ingestem skontrolować sumy i kompletność. Lokalna migawka OSM wystarcza do wyznaczenia osi.

## Zlecenia i odbiór

Propozycja zlecenia paletowego prowadzi od doków hali w bialystok-industrial-c (istniejący wpis hero_depot w overrides.yaml) do magazynu OSM way 1246216306, E 772653 N 616221 w dk8-korycin-10, rozpoznanego w polu poi syntezy. Drugi kandydat to dostawa zaopatrzenia na zaplecze gastronomii OSM node 12544025166 obok km 2,948, około 90 m od osi. Lokalizacja bramy, zgoda na wjazd, promienie manewru, nośność placu i możliwość powrotu zestawu są UNVERIFIED. Wyznaczyć dok na podstawie geometrii placu przed aktywacją oferty.

Weryfikację wizualną i jazdę wykonać po dostarczeniu danych i pomiarach buildu #11. Po zajęciu slotu heavy zbudować najpierw pilota 02–03. Porównać PNG High clear i overcast przed/po z tych samych kamer na szwie, potem sprawdzić mosty nad Brzozówką (km 14,28), koło Popiołówki (km 19,80) i nad Kumiałką (km 26,89), bramę magazynu oraz rozjazd DW671. Sprawdzić graf i przejazd w obu kierunkach, następnie budżet w playerze. Po odbiorze scen użyć zestawu Data/build_regions.d67-etap5.json.


## Ograniczenia dla zestawu

[hgv.csv](hgv.csv) zawiera 43 wpisy z węzłów i dróg highway w pasie 300 m od osi, z lokalnego PBF z 8.11.2026. Sprawdzono hgv, maxweight, maxaxleload, maxheight, maxlength, maxwidth, hazmat i ich warianty po dwukropku. Na 41 drogach występuje maxaxleload=11.5 (nacisk na oś w tonach). Way 244405897 odchodzi w km 7,409 i ma maxweight=10, a way 151082758 w km 19,600 ma maxweight=8. Oba ograniczenia masy dotyczą dróg bocznych. Zerowa odległość w tabeli wynika z ich wspólnych punktów z DK8. Wykluczyć te skręty dla cięższych zestawów. W badanym pasie brak jawnego limitu wysokości w sprawdzonych tagach. Przed aktywacją zleceń zweryfikować oznakowanie bram, skrajnię i relacje zakazów skrętu. Przejezdność dla konkretnej konfiguracji pozostaje UNVERIFIED.
