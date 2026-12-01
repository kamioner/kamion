# ADR roboczy — hero assety Supraśla na DW676

Propozycja do fali 22. Rozwija ADR 0070 i 0320 dla kafla `dw676-suprasl-08`.

- Siedem prototypów z obrysami BDOT10k trafia do istniejącego importera `hero_building`. Wzorzec Grajewa sprawdza aktualny obrys oraz zakres wysokości fundamentu przed zastąpieniem bryły regułowej. Powierzchnie LoD2 zachowują geometrię murów i dachów. Profile hełmów, otwory, podziały elewacji i formę przejazdu opracowano ze zdjęć jako `WORKING_VALUE`. Wschodni i zachodni otwór bramy łączy sklepienie, a dwa krótkie mury przy niej podążają za NMT po liniach OSM. Cień obejmuje LOD0 i LOD1, przejścia LOD są przy 95 i 310 m przy lodBias 1.
- Most stosuje wariant `tied_arch` w regule `truss_bridge` po OSM `w61216958`. Zachowuje siatkę jezdni i jej kolizję. Usuwa podpory regułowe i generyczną balustradę. Dwa łuki rozpięte na proporcji 55/72,75 biegu mają 16 wieszaków, 7 pól X, tablice portalowe i wschodni chodnik. Przekroje, strzałka, prześwit projektowy i detale pod pomostem są `WORKING_VALUE`. Warstwy `buildings` i `buildings_low` mają osobną geometrię.
- Podgląd A/B w Unity wykorzystuje wycinek NMT, graf wybranych osi OSM, produkcyjną ścieżkę meshowania jezdni, import modeli przez format świata i kamery odtwarzalne z `control_cameras_place.authored.json`. Kafel pozostaje `definition_only`. Widoczność wśród zabudowy i drzew oraz styki dojazdów i kładki z pełną sceną wymagają sprawdzenia w fali 22.

Rejestr źródeł i zdjęć w [art-source](../../art-source/world/landmarks/suprasl_church/REFERENCJE.md).

## Korekta po przeglądzie s25

- Brama zachowuje osie LoD2 i ma otwarty obrys portalu oraz sklepienie. Cztery bryły kolizji zapisane w `dims.json` zastępują pełną pryzmę tylko przy udanym imporcie assetu. Szerokość i wysokość kolizji są `WORKING_VALUE`. Przejazd w pełnej scenie pozostaje `UNVERIFIED`.
- Cerkiew i skrzydła korzystają z istniejących zestawów PBR cegły, tynku i dachówek. Łuki, zendrówka, złocenia, okapy, lukarny oraz detale dzwonnicy wynikają z referencji Commons 01–05. Ich wymiary, odcienie i rozstaw są `WORKING_VALUE`.
- Wycinek mostu stosuje produkcyjne oczyszczanie i ograniczenie NMT pod pomostem. Linie krawędziowe są w override osi OSM. Dalsza kontrola obejmuje ciągłość kładki, przyczółki i wodę w pełnym kaflu.
