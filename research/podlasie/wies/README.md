# Podlasie z kabiny ciężarówki

Najpierw odtworzyć rytm wjazdów i przerw między zagrodami. Przy dojeździe kierowca widzi linię szczytów, słupy, rowy i zmiany szerokości pobocza (017, 019, 021, 023). Dopiero obok domu da się rozróżnić wycinane nadokienniki (001–003). Na wyjeździe zostawić otwarcie na pola (004, 118, 127).

## Klucz do zdjęć

Numery wskazują lokalne pliki JPG. [Atrybucja](attribution.csv) wiąże każdy plik z kartą Commons, autorem, wersją licencji, adresem miniatury i SHA-256. Zachowano bajty miniatur Commons. Selekcja z API imageinfo/extmetadata według kryteriów tools/refs/open_sources.py, osobny zapis w repozytorium. 17 CC BY, 26 CC BY-SA i 3 CC0. Referencje dla modelarzy. Przy przekazywaniu zdjęć zachować CSV, przy przeróbkach oznaczyć zmiany i uwzględnić warunki SA. Nie przenosić napisów ani znaków handlowych na modele. Dobór celowy, bez wnioskowania o częstości z liczby zdjęć.

| Obszar | Co widać i jak to przełożyć na scenę |
|---|---|
| Puszcza Knyszyńska i obrzeża | Supraśl 063–065, 068, 071, 074–077, 083 pokazuje długie fronty kalenicowe, cegłę obok drewna, ganek za furtką i dom przy samym chodniku. Dom tkacza 065 przypisać do ulicy miejskiej. W Kruszynianach 101, 103, 105 wprowadzić trawiaste brzegi i cofnięte płoty. |
| Puszcza Białowieska | Białowieża 044, 047, 048 daje studnię pod daszkiem, ogrodzony zespół krzyży i długi budynek przy wodzie. Łaźnia parkowa 048 służy do studiowania materiału. Typowy układ mieszkalny pozostaje UNVERIFIED. |
| Okolice Narwi | Soce 001–003, 011, 013 pokazują szczyt z oknem poddasza, różne układy desek, jasne obramienia, snycerkę i sztachety. Trześcianka 025, 028 i Puchły 033 dają kontrast między zabudową przy asfalcie a drogą gruntową. Nie dodawać okiennic do każdego obramienia. |
| Pogranicze prawosławne | Warstwa punktowa nakładająca się na inne obszary. Porównać kapliczkę 000, krzyże 012, 031, 047 i 132 oraz zieloną cerkiew 016 z wyodrębnioną wieżą. Zachować formę poprzeczek i ogrodzenie konkretnego miejsca. Nie losować wyznania z lokalizacji. |
| Suwalszczyzna | Wigry 135, 145 oraz Smolniki 153, 167. Zostawić widoczne zbocza i daleki plan, osadzić zespoły na lokalnej rzędnej. Wariant kolonijny z przerwami między siedliskami jest hipotezą. Klasztor nie wyznacza skali wiejskiego kościoła. |
| Kurpie | 168–170 pokazują śparogi, szczyt z pionowych desek, białe opaski i dwa rozwiązania płotu. Rozdzielić końce wiatrownic, szalunek i rodzaj płotu. Obiekt skansenowy 169 daje detal historyczny, nie udział takich domów we współczesnej wsi. |

## Trzy rynki

* [Tykocin według NID](https://zabytek.pl/pl/obiekty/tykocin-historyczny-zespol-miasta-tykocin) — zachować oś kościoła i pomnika, niski front placu oraz osobny mały rynek przy synagodze. Dla placu Czarnieckiego obowiązuje nowszy stan z ortofoto GUGiK 2024 opisany w tykocin_rynek_0320.py, z płytą i dwoma trawnikami. Nie sadzić tu proceduralnego parku.
* Knyszyn — odtworzyć przejazd przez Rynek z przebiegu OSM w tools/worldgen/qa/dk65_route_plan.py. [Dom Rynek 17](https://zabytek.pl/pl/obiekty/dom-811520) potwierdza funkcję mieszkalną przy placu. Przeplatać wejścia i witryny według danych lokali. [Zespół kościoła](https://zabytek.pl/pl/obiekty/knyszyn-kosciol-parafialny-pw-sw-jana-apostola-i-ewangelisty) modelować wraz z granicą terenu i zapleczem. Geometrię pierzei sprawdzić na ortofoto przed wdrożeniem.
* [Krynki według NID](https://zabytek.pl/pl/obiekty/krynki-uklad-przestrzenny) — sześcioboczny rynek i 12 promienistych ulic. Najpierw wyznaczyć wloty i narożniki, następnie dzielić pierzeje. Historycznej liczby ulic nie traktować jako liczby współczesnych wlotów dostępnych dla ciężarówki.

## Parametry startowe

**Wszystkie liczby w tabeli to WORKING_VALUE**, do prób na brakujących danych. H w metrach od terenu do najwyższego punktu bryły bez kominów, dla świątyń wraz z wieżą. Kąt połaci w stopniach. D to liczba frontów na 100 m jednej strony drogi w obrębie danego układu. Dla zagrody liczy się dom, zaplecze dziedziczy działkę. S to odległość najbliższej ściany od krawędzi jezdni w metrach. Punkt wymaga potwierdzonej lokalizacji. Zakresy nie są normami drogowymi ani pomiarem. Kolory są opisowe. Szczególnie datowanie kostek, usługi i przemysł pozostają UNVERIFIED.

| Typ | H | Dach | Ściany / pokrycie | D | S | Front |
|---|---:|---|---|---|---:|---|
| Dom szczytowy nad Narwią | 5–8 | dwuspadowy 35–48 | ochra, bordo, brąz / szary lub ceglasty | 3–5 | 4–10 | sztachety, ogródek, brama obok |
| Dom kalenicowy, osada leśna | 5–8 | dwuspadowy 28–42 | naturalne drewno, żółć / matowa szarość | 2–4 | 4–12 | siatka, furtka na osi ganku |
| Chałupa kurpiowska | 5–7 | dwuspadowy 38–48 | ciemne bale, biel / szary | 2–4 | 5–14 | żerdzie lub sztachety |
| Murowany z lat 70.–90., kostka lub przebudowa | 7–10 | stropodach 2–8 lub dobudowany 25–40 | szary tynk, krem / grafit, czerwień | 2–4 | 6–16 | pręty na cokole, podjazd |
| Zagroda kolonijna | 5–9 | dwuspadowy 30–45 | drewno lub jasny tynk / szary | 0–1 | 15–60 | długi dojazd, przerwy w płocie |
| Stodoła poprzeczna | 6–10 | dwuspadowy 30–45 | deski, cegła / blacha szara | zaplecze | 22–65 | wrota na klepisko |
| Obora wzdłuż podwórza | 4–7 | dwuspadowy 18–35 | bielona cegła / szary | zaplecze | 10–35 | niskie okna, wejścia od podwórza |
| Pierzeja rynku | 5–11 | kalenicowy 25–45 | pastel, cegła / rudy, szary | 5–9 | 2–6 | chodnik, przejazd bramny |
| Sklep typu GS | 4–6 | płaski 2–8 | krem, lastryko / papa | punkt | 5–14 | witryna, schodki, dostawa z boku |
| Remiza OSP | 5–9 | płaski lub 20–35 | jasny tynk, czerwone wrota / szary | punkt | 8–20 | wolny plac manewrowy |
| Wiata typu PKS | 2–3 | jednospadowy 3–12 | zielona stal, szary beton / blacha | punkt | 2–5 | ławka, dojście bez płotu |
| Krzyż / kapliczka | 2–5 | bez / daszek 25–45 | drewno, biel / blacha | punkt | 2–9 | niski płotek lub otwarte |
| Cerkiew | 12–28 | wieloczłonowy, hełm | malowane deski / metal | punkt | 10–40 | brama i ogrodzenie |
| Kościół | 15–35 | dwuspadowy 35–55, wieża | cegła lub tynk / rudy | punkt | 8–35 | mur, dojście od placu |
| Silos zbożowy | 8–20 | stożek 20–35 | ocynk / srebrny | zaplecze | 20–60 | przy hali, bez osobnego płotu |
| Tartak | 5–10 | otwarta wiata 12–25 | drewno, stal / szary | punkt | 12–40 | siatka, stosy tarcicy |
| Baza maszyn rolniczych | 6–11 | niski dwuspadowy 10–25 | beton, stal / grafit | punkt | 15–45 | szeroka brama, otwarty plac |

## Kolejność wdrożenia w tools/worldgen

Audyt obejmuje kod i katalogi źródłowe. Nie wykonano inwentaryzacji geometrii wewnątrz każdego GLB. Punktem odniesienia są [badania białostockie](../../cloud2/bialystok-building-typology/README.md) i ADR 0238. Ścieżki modułów poniżej względem streetscape/.

1. **P0 — działka i sylweta.** typology.py ma 9 podtypów i 6 klas renderowania. Zachować klasy. Wprowadzić warianty domu, stodoły i obory jako cechy działki. buildings_mesh.py włącza drewno przez typology lub wall_material. Zachować pierwszeństwo authored_overrides, potem tagów OSM i pomiarów BDOT/LoD. Orientację szczytu wyznaczać z kalenicy względem drogi obsługującej działkę. Bez danych nie obracać obrysu. W plots.py spiąć bramę z dojazdem, barn_yards.py z wrotami, pozostawić rów i przepust. Nie zastawiać przejazdu belami z field_bales.py.
2. **P0 — detal blisko drogi.** Są już lisice, naroża, opaski, pionowe deskowanie szczytu i materiały art-source/world/materials/wood_siding, sztachety oraz ogrodzenia kostek w plots.py. Dodać pary okiennic otwartych i zamkniętych, profilowany nadokiennik, przeszklony ganek, śparogi i płot z nieregularnych poziomych desek. Wspólny atlas, w dalszym LOD zachować kontrast opaski i bryłę ganku. Ziarno z identyfikatora działki, kontrola powtórzeń zestawu u sąsiadów.
3. **P1 — miejsca publiczne.** art-source/world/props zawiera street_props.glb i props_meta.json. furniture.py ma cztery warianty bus_shelter_rural. Dodać murowaną wiatę i słupek z gablotą, tylko przy potwierdzonym przystanku. Rozszerzyć pawilon o sklep z rampą, hall o remizę z segmentowymi wrotami. fire_station_jrg2 jest indywidualnym obiektem miejskim. Dodać krzyże, kapliczkę słupową i studnię. Kotwice z OSM historic=wayside_cross/wayside_shrine lub jawnych korekt. Kościoły i cerkwie weryfikować indywidualnie, jak landmarks/suprasl_church i korycin_church.
4. **P1 — rynki.** Zachować landmarks/tykocin_czarniecki i istniejące kotwice placu. Dla Knyszyna i Krynek przygotować osobne obrysy nawierzchni, segment narożny, witrynę i bramę w pierzei. Wykluczyć płoty zagrodowe z ciągłego chodnika.
5. **P2 — gospodarka.** buildings_mesh.py rozpoznaje silos w grupie przemysłowej. Dodać walec ze stożkiem i podajnikiem, moduł wiaty na słupach, pakiety desek na przekładkach, stos kłód oraz bezmarkową przyczepę i agregat uprawowy. Rozróżniać funkcję po danych zakładu. Nie przypisywać tartaku na podstawie sąsiedztwa lasu.

## Jak sprawdzić prototyp

Na próbce ulicówki i kolonii przeciąć osie dojazdów z frontem ogrodzenia. Raportować zablokowane bramy, obiekty w jezdni, powtórzone sąsiednie fasady i zmianę liczby trójkątów na LOD. Z ortofoto GUGiK w EPSG:2180 pomierzyć S od krawędzi asfaltu, D osobno dla obu stron, z LoD2 wysokość i wznios połaci. Zapisać liczność próby, medianę i rozrzut osobno dla układów. Do tego czasu tabela nie powinna sterować produkcyjnym rozstawianiem budynków. Po wdrożeniu porównać ten sam przejazd High clear i overcast z kadrami 019, 023, 033 i 065.
