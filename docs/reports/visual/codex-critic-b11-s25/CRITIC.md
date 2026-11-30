# Odbiór statyczny playera #11

**FAIL dla zestawu.** 30 z 34 kadrów przechodzi ocenę pojedynczego obrazu. Jeden FAIL to celowo wyłączony daleki pierścień. Pozostałe trzy dotyczą bliskiej roślinności w Low. Warianty opisane jako High przechodzą poza próbą diagnostyczną far-ring OFF.

Źródło: archiwalne `regen-wave-18-s25/artifacts/build11-s25/results/runs/*/screen.png`, WindowsPlayer 0.1.0 (b48e83a0b6-dirty). Ocena według §2, §4 i §5 docs/06. Numery odpowiadają miniaturom 960 × 540. PASS oznacza brak blokującej wady w widocznym zakresie danego kadru. Nazwy high60/low30 opisują ustawienia przebiegu; nie są wynikiem pomiaru FPS.

## Usterki i porównania

- **P1 · Widoczny koniec świata w kontroli ujemnej.** W Knyszynie OFF pozostawia płaską granicę pól na tle szarego nieba. ON przy tej samej kamerze `edge-north` przywraca sylwetę lasu i przewody. Oba przebiegi mają `-stream 1`. Zachować domyślny pierścień i tę kamerę jako kontrolę regresji. [OFF u góry, ON u dołu](../../../../artifacts/codex-critic-b11-s25/wycinki/farring.png)
- **P2 · Bliskie korony Low.** Na Kleeberga znikają drobne gałęzie, a w koronie pojawiają się duże wycięcia. Na DK65 giną wewnętrzne podziały korony przy zjeździe. W Knyszynie prawe drzewo ma jasny pień i drobny ażurowy obrys obok ciemnej, zbitej masy. Sprawdzić dobór LOD i pokrycie maski alfa z tych samych kamer przed zmianą zasięgu całej roślinności. Każdy wycinek pokazuje High nad Low. [Kleeberga](../../../../artifacts/codex-critic-b11-s25/wycinki/korony.png) · [DK65](../../../../artifacts/codex-critic-b11-s25/wycinki/dk65.png) · [Knyszyn](../../../../artifacts/codex-critic-b11-s25/wycinki/knyszyn.png)
- **P3 · Hierarchia HUD.** W lewym dolnym rogu jasna mapa dominuje nad ciemnym panelem deski. Pozycja i kierunek jazdy są czytelne; mały przycisk klaksonu łatwo przeoczyć. Sprawdzić czytelność etykiety w docelowej skali interfejsu. [Industrial-C High](../../../../artifacts/codex-critic-b11-s25/wycinki/hud.png)
- **Cardedge OFF → ON, PASS → PASS.** Mączka, ta sama kamera `route_s0440`. Na tle nieba w obu próbach widać prześwity między gałęziami. W miniaturze nie widać rozstrzygającej poprawy obrysu od przełącznika. [OFF nad ON](../../../../artifacts/codex-critic-b11-s25/wycinki/cardedge.png)
- **Mirror-floor OFF → ON, PASS → PASS.** Bojary, kabina na 612 m trasy. W prawych szkłach bariera, krawędź jezdni i bok pojazdu dają punkty odniesienia przy obu ustawieniach. Nie ma widocznego zaniku odbicia ani wyraźnego odzyskania szczegółu w cieniu. Nocne cofanie i częstotliwość odświeżania pozostają UNVERIFIED. [OFF nad ON](../../../../artifacts/codex-critic-b11-s25/wycinki/mirror-floor.png)
- **Mickiewicza.** Metadane podają `dw678_ciolkowskiego` dla High oraz `roundabout_03_above` dla Low. Każdy obraz oceniono osobno. Do porównania jakości miasta potrzebne są oba profile na tej samej kamerze. [High nad Low](../../../../artifacts/codex-critic-b11-s25/wycinki/kamera.png)

Na oglądanych drogach nie stwierdzono jednoznacznej dziury odsłaniającej niebo pod jezdnią. Jedna klatka na przebieg nie rozstrzyga o czasie doładowania kafla, przeskokach LOD, z-fightingu w ruchu ani migotaniu przewodów i linii. To obszary UNVERIFIED. W archiwum nie ma równoważnej serii przed i po zmianie buildu w High clear i overcast.

## Decyzje dla wszystkich kadrów

| Przebieg | Wynik | Obserwacja |
|---|---|---|
| [ab-cardedge-off](../../../../artifacts/codex-critic-b11-s25/kadry/01-ab-cardedge-off.png) | PASS | Na skraju prawej korony widać warstwy gałęzi. Brak dominującej prostokątnej obwódki. |
| [ab-cardedge-on](../../../../artifacts/codex-critic-b11-s25/kadry/02-ab-cardedge-on.png) | PASS | Po włączeniu obrys przy niebie wygląda podobnie. Rów i obie jezdnie pozostają ciągłe. |
| [ab-farring-off](../../../../artifacts/codex-critic-b11-s25/kadry/03-ab-farring-off.png) | FAIL | P1 · Po wyłączeniu dalekiego pierścienia za polami zostaje pozioma, niemal pusta granica świata. |
| [ab-farring-on](../../../../artifacts/codex-critic-b11-s25/kadry/04-ab-farring-on.png) | PASS | Na tej samej granicy las ma zróżnicowaną wysokość. Pola dochodzą do jego podstawy. |
| [ab-mirror-floor-off](../../../../artifacts/codex-critic-b11-s25/kadry/05-ab-mirror-floor-off.png) | PASS | Prawe górne szkło pokazuje ścianę i krawędź pasa, dolne bok zestawu i barierę. |
| [ab-mirror-floor-on](../../../../artifacts/codex-critic-b11-s25/kadry/06-ab-mirror-floor-on.png) | PASS | Te same punkty odniesienia mieszczą się w obu szkłach. Odbicie w cieniu jest ciemne, lecz zachowuje kontury. |
| [cab-bojary-high60](../../../../artifacts/codex-critic-b11-s25/kadry/07-cab-bojary-high60.png) | PASS | Mapa i prędkość mieszczą się pod widokiem drogi. Cztery szkła rozdzielają widok daleki i bliski. |
| [cab-bojary-low30](../../../../artifacts/codex-critic-b11-s25/kadry/08-cab-bojary-low30.png) | PASS | Ściana i krawędź pasa pozostają widoczne w prawym lustrze. Granica cienia na jezdni jest ostra. |
| [cab-c-high60](../../../../artifacts/codex-critic-b11-s25/kadry/09-cab-c-high60.png) | PASS | Słupy wiaduktu i bariera prowadzą wzrok wzdłuż drogi. Dolne prawe szkło obejmuje pobocze. |
| [cab-c-low30](../../../../artifacts/codex-critic-b11-s25/kadry/10-cab-c-low30.png) | PASS | Droga pod wiaduktem pozostaje czytelna. Mapa i panel hamulca nie zasłaniają pasa. |
| [cab-maczka-high60](../../../../artifacts/codex-critic-b11-s25/kadry/11-cab-maczka-high60.png) | PASS | Obie jezdnie można prześledzić do horyzontu. W prawym górnym szkle widać linię krawędziową. |
| [cab-mickiewicza-high60](../../../../artifacts/codex-critic-b11-s25/kadry/12-cab-mickiewicza-high60.png) | PASS | Podział jezdni i pobocza czytelny przez szybę oraz w prawych szkłach. Zabudowa skupia się w oddali. |
| [city-bialystok-bojary-high60](../../../../artifacts/codex-critic-b11-s25/kadry/13-city-bialystok-bojary-high60.png) | PASS | Mur, szyna bariery i ich cienie zbiegają się zgodnie z perspektywą. Linie pasa ciągłe. |
| [city-bialystok-bojary-low30](../../../../artifacts/codex-critic-b11-s25/kadry/14-city-bialystok-bojary-low30.png) | PASS | Zachowana geometria wykopu. Prawy cień ma wyraźnie twardszą granicę niż na High. |
| [city-bialystok-industrial-c-high60](../../../../artifacts/codex-critic-b11-s25/kadry/15-city-bialystok-industrial-c-high60.png) | PASS | Przejście, znak kierunkowy i czerwone podpory identyfikują skrzyżowanie. Pas nasadzeń ma równą krawędź. |
| [city-bialystok-industrial-c-low30](../../../../artifacts/codex-critic-b11-s25/kadry/16-city-bialystok-industrial-c-low30.png) | PASS | Zebra i znak pozostają czytelne na tle cienia estakady. Nasadzenia tworzą jednolity pas. |
| [city-bialystok-kleeberga-high60](../../../../artifacts/codex-critic-b11-s25/kadry/17-city-bialystok-kleeberga-high60.png) | PASS | Na prawym poboczu widać kępki i drobne prześwity w koronach. Przewody da się prześledzić do słupów. |
| [city-bialystok-kleeberga-low30](../../../../artifacts/codex-critic-b11-s25/kadry/18-city-bialystok-kleeberga-low30.png) | FAIL | P2 · Bliskie prawe korony mają duże jednolite płaty i ostre otwory. Uproszczenie widać z poziomu kierowcy. |
| [city-bialystok-krywlany-high60](../../../../artifacts/codex-critic-b11-s25/kadry/19-city-bialystok-krywlany-high60.png) | PASS | Strzałki, sygnalizator i zebra czytelne. Fasada po lewej wyraźnie oddziela się od chodnika. |
| [city-bialystok-krywlany-low30](../../../../artifacts/codex-critic-b11-s25/kadry/20-city-bialystok-krywlany-low30.png) | PASS | Piktogramy na jezdni zachowują kształt. Prawe korony zlewają się mocniej, ale nie przesłaniają sygnalizatora. |
| [city-bialystok-maczka-high60](../../../../artifacts/codex-critic-b11-s25/kadry/21-city-bialystok-maczka-high60.png) | PASS | Warstwy drzew i trawy różnicują pobocze. Krawędzie jezdni pozostają ciągłe. |
| [city-bialystok-maczka-low30](../../../../artifacts/codex-critic-b11-s25/kadry/22-city-bialystok-maczka-low30.png) | PASS | Rów ma gładsze pokrycie, zwarcie koron jest mniejsze. Linia drogi zachowana w głąb kadru. |
| [city-bialystok-mickiewicza-high60](../../../../artifacts/codex-critic-b11-s25/kadry/23-city-bialystok-mickiewicza-high60.png) | PASS | Słupy, chodnik i boczna jezdnia prowadzą w głąb ulicy. Jest to widok z drogi. |
| [city-bialystok-mickiewicza-low30](../../../../artifacts/codex-critic-b11-s25/kadry/24-city-bialystok-mickiewicza-low30.png) | PASS | Widok z góry pokazuje rondo, domy i blok z dziedzińcem. Porównanie profili wymaga powtórki kamery. |
| [city-bialystok-wygoda-high60](../../../../artifacts/codex-critic-b11-s25/kadry/25-city-bialystok-wygoda-high60.png) | PASS | Cztery wloty, przejścia i wyspa porządkują widok z góry. Sąsiednie dachy mają różne kształty. |
| [city-bialystok-wygoda-low30](../../../../artifacts/codex-critic-b11-s25/kadry/26-city-bialystok-wygoda-low30.png) | PASS | Układ ronda czytelny. Przy dolnej prawej krawędzi korony tworzą ciemniejsze skupisko. |
| [city-knyszyn-high60](../../../../artifacts/codex-critic-b11-s25/kadry/27-city-knyszyn-high60.png) | PASS | Ogrodzenia, chodnik z kostki i dachy domów różnicują ulicę. Korony mają czytelne gałęzie. |
| [city-knyszyn-low30](../../../../artifacts/codex-critic-b11-s25/kadry/28-city-knyszyn-low30.png) | FAIL | P2 · Po prawej drobna korona przy brzegu i zbite zielone płaty nad płotem wyglądają jak różne reprezentacje tego samego drzewostanu. |
| [city-monki-high60](../../../../artifacts/codex-critic-b11-s25/kadry/29-city-monki-high60.png) | PASS | Zebra prowadzi do chodnika. Znak pierwszeństwa odcina się od jasnej fasady. |
| [city-monki-low30](../../../../artifacts/codex-critic-b11-s25/kadry/30-city-monki-low30.png) | PASS | Układ przejścia i łuku zachowany. Cienkie słupki znaków widoczne na tle nawierzchni. |
| [ref-dk65-07-high60](../../../../artifacts/codex-critic-b11-s25/kadry/31-ref-dk65-07-high60.png) | PASS | Widać zjazd po lewej, rów i granicę pól. W lewym lustrze można odczytać przebieg pasa. |
| [ref-dk65-07-low30](../../../../artifacts/codex-critic-b11-s25/kadry/32-ref-dk65-07-low30.png) | FAIL | P2 · Przy drodze po prawej bliskie drzewa mają płaskie, poszarpane korony, szczególnie na tle nieba. Cztery lustra mają obraz. |
| [ref-knyszyn-w-high60](../../../../artifacts/codex-critic-b11-s25/kadry/33-ref-knyszyn-w-high60.png) | PASS | Ogrodzenia i drzewa różnicują zabudowę. Prędkość odczytywalna poniżej osi widoku. |
| [ref-knyszyn-w-low30](../../../../artifacts/codex-critic-b11-s25/kadry/34-ref-knyszyn-w-low30.png) | PASS | Droga i ogrodzenia pozostają czytelne. Korona nad prawą posesją ma bardziej jednorodną zieleń. |

