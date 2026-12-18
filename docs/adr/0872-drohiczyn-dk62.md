# ADR 0872 — Drohiczyn, podlaskie-085-058

Status WORKING_ASSUMPTION, karta 486. Przyjąć do kontroli GIS. Odbiór Win64 oczekuje uzgodnienia z liderem.

## Decyzja

Prowadzimy trasę kontrolną DK62 z W (746251, 510893.698) na E (748299, 510268.273), 2141,4 m, 1071 punktów. OSM 261108, ways 220530320, 1509126779, 31581160. Oba kierunki po 14 węzłów. Wszystkie trzy mają maxaxleload 8 t. Brak tagów hgv i construction na osi oraz relacji zakazu skrętu w ekstrakcie. Znaki, bieżące roboty i legalność konkretnego zestawu UNVERIFIED. Bez zmian geometrii i bez przypisania wzorca zabudowy.

## Źródła i wynik

Rejestr prep5, powiaty 2010 i 1426. Wskazany cache prep5 niedostępny, odtworzony lokalnie wg manifestów z GUGiK i lokalnego PBF. CheckOnly i DetachDerived 0 na fizycznej ścieżce D, 15/15 SHA. Ingest exit 1 z komunikatem accepted offline index, zgodnie z nim build_region --offline-index exit 0. Zachowano sources.authored.json, bez fallback. Indeks offline zamiast ponownego zapytania WFS. Bbox EPSG:2180 [746251,509183,748299,511231], kotwica [747275,510207,139.62]. NMT 2025 PL-EVRF2007-NH 2049², 0 braków, 111,69–154,83 m. Orto RGB 2024 8192². Bbox OSM obejmuje pole, kompletności poza granicą ekstraktu nie potwierdzono.

Plan 7578,2 m i 115 budynków WORKING_VALUE. Graf 7524,392 m, 57 węzłów i 53 krawędzie. 124 obrysy (117 BDOT10k, 7 OSM). Różne źródła i zakres filtracji, przyczyna różnicy długości UNVERIFIED. Osiem składowych bez uwzględnienia kierunku, DK62 obejmuje 32 węzły i 33 krawędzie. Nie zakładać dojazdu do wszystkich posesji. Pętla 245348999 jednokierunkowa. 9 bram bez width, brak węzłów highway=bus_stop w polu. Szczegóły access.log. Na detail.png oś na zachodzie biegnie po jezdni mimo sygnału mediany przesunięcia 6,06 m w QA. Widoczne dwa wjazdy pętli północnej i trzy krótkie wjazdy w rejonie 747894,510392. Kontrola punktowa, szerokości w świetle bram UNVERIFIED.

## Szwy i wyjątki

E z 086-058 ma 11 przejść drogowych, 0 FAIL, 0 UWAGA, 3 wpisy przejść ADR 0275 na 1199243959 i 1490944186. DK62 różnica osi i wysokości 0 m, jezdnia 7,5 m, NMT 2025 po obu stronach 147,52 m na osi. W tylko DK62, N przy x 747149,183 oraz 748237,634, S brak. Brak grafów W/N/S do porównania. Wszystkie przecięcia w checkGIS.log.

Route obstacles 0 kolizji i 0 wizualnych przeszkód. Jedna próbka bez nawierzchni w lokalnym (-1024.514,685.025) poza W. Wymaga kontroli z 084-058 przed startem samodzielnym. Poza trasą verge_grass na dojeździe 1509126790 przy (748089.61,510181.61), sprawdzić w playerze. Brak podejrzanych zamknięć i ścian terenu powyżej 0,15 m.

## Odtworzenie

Po stagingu wg scripts/stage-podlasie.ps1 użyć wgpy.cmd, build_region.py --region podlaskie-085-058 --offline-index, następnie w slocie heavy build_world.py --region podlaskie-085-058 --check-route oraz --context --refresh-restrictions i scripts/export-route.py --region podlaskie-085-058. Szczegóły w artifacts/tile-podlaskie-085-058-s25/WYNIKI.md.
