# B-037 — Równoległe parkowanie z osi drogi i sylwetki LOD2

Status roboczy. Uzupełnienie ADR 0041 i 0078, z zachowaniem atlasu ADR 0153.

Ekstraktor zapisuje kierunkowe odcinki OSM w opcjonalnym polu `osm.parking_ways`. Tryb `--refresh-parking` uzupełnia to pole w istniejących źródłach. Lewa i prawa strona odnoszą się do kierunku zapisu drogi, także po przycięciu do kafla. Obsługiwane są jawne równoległe zatoki `street_side` w obecnym i dawnym schemacie OSM. Oznaczenia `lane` pojawiają się w raporcie jako `in_carriageway`. Pas ruchu i chodnik mają pierwszeństwo. Tagi parkowania na krawężniku lub częściowo na nim wymagają danych o szerokości i przebiegu wolnego chodnika.

Reguła wyznacza skraj jezdni z eksportowanej geometrii. Pełny obrys pojazdu musi zmieścić się na podpartej nawierzchni typu plac i ominąć geometrię drogową, budynki, korytarz trasy, istniejące parkowanie poligonowe i miejsca objęte wykluczeniem. Odstęp od końca odcinka 8 m, skok stanowisk 6 m, zasięg szukania skraju 14 m i margines 0,42 m od jezdni mają status WORKING_VALUE. Źródło instancji zawiera ID drogi, część kaflową i stronę. Pola `bays` i `placed` liczą odpowiednio miejsca spełniające kontrolę przestrzenną w chwili próby i dodane instancje.

LOD2 obejmuje punkt łuku maski i większą boczną szybę kabiny furgonu przy pełnym boku przestrzeni ładunkowej. Odcień `van_white2` zmienia się na przygaszony niebieskoszary (WORKING_VALUE) przy zachowaniu istniejących identyfikatorów. 27 prototypów zużywa 86–90 → 90–94 trójkąty LOD2 przy limicie 96 i dwóch podsiatkach na prototyp. Progi przełączania LOD wynikają z ADR 0041 i aktualnego importera.

Geometria zatok na syntetycznym wejściu przeszła próbę bez nakładania na jezdnię lub chodnik. W zapisanym OSM kafla C jest 16 poligonów `parking=street_side` i zero odcinków osi z taką zatoką. Trzy zmierzone odcinki `lane` w Bojarach i Tykocinie nie tworzą nowych instancji. Odbiór Unity High clear/overcast po imporcie wykonuje lider pod slotem heavy.
