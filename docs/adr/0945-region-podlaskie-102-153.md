# ADR 0945 — DW651 na północ od Sejn

Status częściowy, WORKING_VALUE. Dla podlaskie-102-153 (2, 53) wybieramy W–S po OSM 254167413. EPSG:2180 [781067,703743,783115,705791], kotwica [782091,704767], Z UNVERIFIED. Pin NMT 2024 zgodny z południem, bez porównania próbek.

## Przebieg i zawracanie

Przecięcie osi z bbox daje 1637,515 m od [781067,704846.881] do [782198.856,703743]. Południe odpowiada grafowi 102-152 do 0,001 m. Zachód bez grafu. DW651 nie przecina N ani E. Pozostałe przecięcia zawiera osm.log. Brak tagów oneway, hgv, access, construction na tej way i relacji zakazu w polu w PBF 261108. Aktualny stan robót i legalność dla zestawu UNVERIFIED.

Sześć węzłów bocznych prowadzi na track lub service. Bez pomiarów bram i obwiedni nie wyznaczamy tam nawrotu. Graf skierowany 102-152 i 103-152 daje od szwu S do DW653 [783115,702571.160] 1821,64 m, powrót 1890,59 m. Kandydat do próby nawrotu poza polem od [783237.789,702602.989] przez 693807782 → 254161714 → 693807783 ma 144,902 m. Kontynuować ku 309782981. Zakaz no_u_turn z 693807783 na 693807782 oraz z 693807784 na 693807785 wyklucza bezpośrednie skróty. Wynik topologiczny, do sprawdzenia promienie, kolizje i dojazd do konkretnego celu.

## Odbiór

Brak cache prep5. Po przywróceniu wykonać CheckOnly, DetachDerived, build_region --offline-index i --check-route przed budową świata. Kamery w obu kierunkach i punkty na szwach wymagają odbioru High. Bez wyboru typologii do porównania orto i BDOT10k.
