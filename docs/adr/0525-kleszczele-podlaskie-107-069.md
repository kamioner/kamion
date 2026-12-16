# ADR 0525 — Kleszczele, podlaskie-107-069

Karta 140, plan 189. GIS wygenerowany, odbiór przejazdu warunkowy. Według ADR 0203 pole (7, −31), EPSG:2180 [791307,531711,793355,533759]. Kotwica (792331,532735,162.75), PL-EVRF2007-NH. NMT 2025 i orto 2024 z indeksu prep3, GUGiK BDOT10k 2005, LoD1/2, Geofabrik podlaskie-261108 © OpenStreetMap contributors ODbL.

## Decyzja

Jak w ADR 0166 przyjmujemy trasę kontrolną. Roboczy wlot DK66 od północy przez rondo do południowej granicy zapewnia przejazd przez szeroki wlot oraz zabudowę miejską. Wlot do gry zatwierdza lider. DW685 odchodzi na wschód. Pozostawiono geometrię generatora i obrysy źródłowe. Bez potwierdzenia funkcji i obrysu nie dodano wzorca dworca ani cerkwi. Punkty QA i punkty końcowe są jawne w katalogu regionu.

| Sąsiad | Liczba przecięć | Oś główna XYZ, wysokość terenu |
|---|---:|---|
| 107-070 N | 2 | DK66 793078.087, 533759, 176.48 |
| 107-068 S | 3 | DK66 792948.612, 531711, 161.33 |
| 108-069 E | 7 | DW685 793355, 532694.837, 167.92 |
| 106-069 W | 0 | brak portalu drogowego |

## Ograniczenia i odbiór

Na DK66 OSM podaje 8 t/oś. DMC, skrajnia rzeczywista, aktualne roboty i legalność konkretnego zestawu UNVERIFIED. Kontrola grafu przeszła w obu kierunkach. Na powrocie próbki poza rdzeniem wymagają streamingu sąsiadów. Pięć lane_blind_end poza kierunkiem podstawowym wymaga kontroli, zwłaszcza w259709090 → w60105332 na powrocie oraz w49403973 → w208618320 na DW685. Dwa kadry High przekraczają porównawczy próg 2 mln trójkątów.

Odtwarzanie przez wgpy.cmd po prywatnym stagingu prep3. build_region.py --offline-index, następnie pod heavy build_world.py --check-route oraz --context --refresh-restrictions, scripts/export-route.py, wszędzie --region podlaskie-107-069. Szczegóły w artifacts/tile-podlaskie-107-069-s25/WYNIKI.md.
