# ADR 0457 — Siemiatycze, podlaskie-093-060

## Decyzja
Karta 72, pole (-7, -40) siatki ADR 0203. Stosujemy ADR 0166 i wejścia offline prep2.
Trasą kontrolną jest ul. 11 Listopada (DK19) od W (762635, 513687.091) do S
(762831.756, 513279), EPSG:2180. Są to węzły graniczne grafu OSM 261108.
DW693 prowadzi osobno z zachodu na wschód przez rondo Solidarności. Zachowujemy
jednokierunkowe wloty i wyspę. Kamery kontrolują szwy obu dróg i rondo.

## Weryfikacja
DK19 ma 455,551 m w obu kierunkach, maxaxleload=11.5 na trzech way. W grafie
bez tagu zakazu HGV i bez budowy na tej osi. To ocena danych, legalność konkretnego
zestawu UNVERIFIED. DW693 ma 2457,734 m krawędzi i ścieżki 2289,210 / 2286,574 m.
Graf obejmuje 34,152343 km. Z planu 37,5301 km odpada 3377,721 m parking_aisle
(3373,793 m service i 3,928 m secondary_link). Nie dodajemy dojazdów do miejsc
postojowych ani planowanych jezdni do trasy.

## Zabudowa i odbiór
Siemiatycze 0923360 obejmują Słowiczyn 0923414 i Zamoście 0923437.
1998 centroidów BDOT w polu, 2010 obrysów przecinających pole i 119 uzupełnień OSM.
Liczba uzupełnień nie określa zabudowy Zamościa. Wśród 2129 brył przeważają domy
jednorodzinne (1281) i budynki gospodarcze (469). Domy bocznych ulic i równoległe
bloki porównać z S01 i S03 z research/podlasie/siemiatycze, parametry WORKING_VALUE.
Orto 2024 i BDOT potwierdzają lokalizacje cerkwi i obu kościołów. Kaplica w obrysie
klasztoru, Sala Królestwa w obrysie domu, funkcje do kontroli. Nie zastępujemy
typologii na podstawie samego punktu. Odbiór wymaga weryfikacji zapór z aktywnym
sąsiadem 092-060 i przejazdu przez szew w playerze.

## Odtworzenie kontekstu i wyniki
W tej rewizji roads/context.py wywołuje load_layers() bez bbox. Domyślne okno
Białegostoku daje 0 punktów i 0 linii. W prywatnym procesie przed uruchomieniem
build_world.py ustawiono osm_extract.BBOX_WGS84 na tuple z osm_bbox_wgs84
w sources.authored.json (regional.py w dowodach). --context --refresh-restrictions
dało 208 punktów i 284 linie. Lider powinien przenieść wybór bbox do generatora.
Nie nadpisywać wyniku domyślnym --context przed tą zmianą.

ADR 0300 nie wykazał kolizji. Obie próbki bez podłoża wypadają poza polem
(E lokalne −1025,907 i N lokalne −1024,534). Sprawdzić ciągłość W i S w playerze.
Na trasie pozostały lane_blind_end przy n6797479873 i n6797479868. Bez potwierdzenia
relacji pasów nie wymuszamy skrętów. Odbiór warunkowy.
