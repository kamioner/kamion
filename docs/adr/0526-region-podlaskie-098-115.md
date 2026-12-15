# ADR 0526 — Podlaskie 098-115, obrzeże Korycina

## Decyzja

Karta 141, plan 1704, siatka ADR 0203 (-2, 15). EPSG:2180 [772875,625919,774923,627967], kotwica [773899,626943,140.28], PL-EVRF2007-NH. Prywatny staging wg ADR 0166 i prep3. Źródła GUGiK 2011 BDOT10k, LoD1 2024, LoD2 2017, NMT 2025, orto 2024 i Geofabrik podlaskie-261108 © OpenStreetMap contributors ODbL.

Wybieram drogę W–E przez węzeł 1639236405, ways 151082703 i 151082755 (unsigned_ref 1313B i 1316B). Graf pozwala jechać w obu kierunkach, 5 węzłów, 2130,15 m po osi. Brak tagów budowy, zakazu HGV i ograniczeń skrętu na trasie w przypiętym OSM. Stan terenowy UNVERIFIED. Wykluczam z rekomendacji odcinki 400512518 i 151082794 (10 t) i most 400512515 (15 t). Parametry domyślne grafu, w tym pasy, są WORKING_VALUE.

Korycin ma 0 centroidów budynków w części ADMS_A na kaflu. Brak podstaw do dodania rynku, parkingu DK8 lub dominanty. Zachowano obrysy z danych i pustą listę overrides. Pięć porównań orto–GLB potwierdza układ wlotów, załamanie osi i położenie zjazdu na północ przy 8862754417. Tam GLB rozszerza asfalt na gardle drogi oznaczonej unpaved. Do kontroli w playerze również malowanie osi i wjazdy między domami na zachodzie. Na północnej drodze w ortho_alignment widoczne przesunięcie osi 151082699 względem orto 2024. Bez korekty przed sprawdzeniem nowszego przebiegu.

## Szwy i konsekwencje

Przecięcia końców krawędzi w metrach, powiązania OSM w axis.log. Pary UNVERIFIED, w rewizji brak grafów sąsiadów.

| Sąsiad | Stała | Zmienna |
|---|---|---|
| W dk8-korycin-17 | X 772875 | Y 627034.961, 627899.319 |
| E podlaskie-099-115 | X 774923 | Y 625992.570, 627101.780 |
| S dk8-korycin-15 | Y 625919 | X 774536.393 |
| N podlaskie-098-116 | Y 627967 | X 773833.810, 773891.290, 774112.310, 774674.388 |

Na N trzy różne przecięcia odwołują się do węzła 1639237272 poza granicą. Sprawdzić ciągłość po way i XY. Trasa ma 0 kolizji i jedną próbkę bez nawierzchni w EN [1024.478,157.358], poza E. Wymaga kontekstu sąsiada. Odbiór po integracji szwów i przejazdach Win64.
