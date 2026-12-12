## Szwy — podsumowanie

| para | szew | dróg | na trasie | FAIL | UWAGA | PRZEJŚCIE |
|---|---|---|---|---|---|---|
| bialystok-dojlidy-izabelin / bialystok-dojlidy | y = 589055 | 1 | 1 | 0 | 0 | 0 |
| bialystok-dojlidy-izabelin / bialystok-dojlidy-gorne | x = 781067 | 5 | 1 | 0 | 0 | 1 |
| bialystok-dojlidy-izabelin / bialystok-krywlany-olmonty | x = 779019 | 5 | 1 | 0 | 0 | 1 |

## FAIL / UWAGA / PRZEJŚCIE

| para | droga / id | parametr | lewa | prawa | Δ | wynik | źródło |
|---|---|---|---|---|---|---|---|
| bialystok-dojlidy-izabelin / bialystok-dojlidy-gorne | w208415200 tertiary | przejście szerokości (ADR 0275) | jezdnia 6.00 → 6.00 m na 12.5 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | jezdnia 6.00 → 6.00 m na 12.5 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | 0.25 | PRZEJŚCIE | derived:seam_taper — przekroje nominalne różnią się (największy skok krawędzi 0.250 m); krzywa S 25.0 m, połowa w każdym kaflu |
| bialystok-dojlidy-izabelin / bialystok-krywlany-olmonty | w208413730 residential | przejście szerokości (ADR 0275) | jezdnia 6.00 → 6.00 m na 12.5 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | jezdnia 6.00 → 6.00 m na 12.5 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | 0.25 | PRZEJŚCIE | derived:seam_taper — przekroje nominalne różnią się (największy skok krawędzi 0.250 m); krzywa S 25.0 m, połowa w każdym kaflu |

## Drogi trasy — wszystkie parametry

| para | droga / id | parametr | lewa | prawa | Δ | wynik | źródło |
|---|---|---|---|---|---|---|---|
| bialystok-dojlidy-izabelin / bialystok-dojlidy | w977514050 tertiary (trasa) | szerokość jezdni [m] | 6 | 6 | 0 | OK | derived:network |
| bialystok-dojlidy-izabelin / bialystok-dojlidy | w977514050 tertiary (trasa) | pasy × szer. pasa [m] | 2 × 3.00 | 2 × 3.00 | — | OK | derived:network |
| bialystok-dojlidy-izabelin / bialystok-dojlidy | w977514050 tertiary (trasa) | opaska (edge_strip) [m] | 0 | 0 | 0 | OK | derived:network |
| bialystok-dojlidy-izabelin / bialystok-dojlidy | w977514050 tertiary (trasa) | rozstaw linii krawędziowych [m] | — | — | — | OK | derived:network |
| bialystok-dojlidy-izabelin / bialystok-dojlidy | w977514050 tertiary (trasa) | szer. linii krawędziowej [m] | — | — | — | OK | derived:network |
| bialystok-dojlidy-izabelin / bialystok-dojlidy | w977514050 tertiary (trasa) | linia krawędziowa L | brak | brak | — | OK | derived:network |
| bialystok-dojlidy-izabelin / bialystok-dojlidy | w977514050 tertiary (trasa) | linia krawędziowa P | brak | brak | — | OK | derived:network |
| bialystok-dojlidy-izabelin / bialystok-dojlidy | w977514050 tertiary (trasa) | linia środkowa | P-1b przerywana (2/4) | P-1b przerywana (2/4) | — | OK | derived:network |
| bialystok-dojlidy-izabelin / bialystok-dojlidy | w977514050 tertiary (trasa) | krawędź asfaltu L [m od osi] | 3 | 3 | 0 | OK | derived:network (hw + pobocze utwardzone) |
| bialystok-dojlidy-izabelin / bialystok-dojlidy | w977514050 tertiary (trasa) | pobocze L | krawężnik | krawężnik | — | OK | derived:network (assign_sides, 2. przebieg) |
| bialystok-dojlidy-izabelin / bialystok-dojlidy | w977514050 tertiary (trasa) | krawędź asfaltu P [m od osi] | 3 | 3 | 0 | OK | derived:network (hw + pobocze utwardzone) |
| bialystok-dojlidy-izabelin / bialystok-dojlidy | w977514050 tertiary (trasa) | pobocze P | krawężnik | krawężnik | — | OK | derived:network (assign_sides, 2. przebieg) |
| bialystok-dojlidy-izabelin / bialystok-dojlidy | w977514050 tertiary (trasa) | oświetlenie | reguła klasy | reguła klasy | — | OK | derived:network |
| bialystok-dojlidy-izabelin / bialystok-dojlidy | w977514050 tertiary (trasa) | wys. terenu w osi Z [m] | 156.96 | — | — | N/D | graph:z_terrain (NMT wave-offline-nmt-bialystok-dojlidy-izabelin) / brak (z_terrain = null na krawędzi S/E kafla; NMT gugik-nmt-2025-bialystok-dojlidy) — Y drogi nie ma w generated/*.json (chunki glb w Data/raw); z_terrain tylko po jednej stronie. Różne roczniki NMT (? / 2025): możliwy skok terenu ≤ 0,5 m (ADR 0214) |
| bialystok-dojlidy-izabelin / bialystok-dojlidy | w977514050 tertiary (trasa) | szer. jezdni ostatni build [m] | 6 | 6 | 0 | OK | generated:roads_qa |
| bialystok-dojlidy-izabelin / bialystok-dojlidy | w977514050 tertiary (trasa) | położenie osi na szwie [m] | (780699.99, 589055.00) | (780699.99, 589055.00) | 0 | OK | derived:network |
| bialystok-dojlidy-izabelin / bialystok-dojlidy-gorne | w977514049 tertiary (trasa) | szerokość jezdni [m] | 6 | 6 | 0 | OK | derived:network |
| bialystok-dojlidy-izabelin / bialystok-dojlidy-gorne | w977514049 tertiary (trasa) | pasy × szer. pasa [m] | 2 × 3.00 | 2 × 3.00 | — | OK | derived:network |
| bialystok-dojlidy-izabelin / bialystok-dojlidy-gorne | w977514049 tertiary (trasa) | opaska (edge_strip) [m] | 0 | 0 | 0 | OK | derived:network |
| bialystok-dojlidy-izabelin / bialystok-dojlidy-gorne | w977514049 tertiary (trasa) | rozstaw linii krawędziowych [m] | — | — | — | OK | derived:network |
| bialystok-dojlidy-izabelin / bialystok-dojlidy-gorne | w977514049 tertiary (trasa) | szer. linii krawędziowej [m] | — | — | — | OK | derived:network |
| bialystok-dojlidy-izabelin / bialystok-dojlidy-gorne | w977514049 tertiary (trasa) | linia krawędziowa L | brak | brak | — | OK | derived:network |
| bialystok-dojlidy-izabelin / bialystok-dojlidy-gorne | w977514049 tertiary (trasa) | linia krawędziowa P | brak | brak | — | OK | derived:network |
| bialystok-dojlidy-izabelin / bialystok-dojlidy-gorne | w977514049 tertiary (trasa) | linia środkowa | P-1b przerywana (2/4) | P-1b przerywana (2/4) | — | OK | derived:network |
| bialystok-dojlidy-izabelin / bialystok-dojlidy-gorne | w977514049 tertiary (trasa) | krawędź asfaltu P [m od osi] | 3 | 3 | 0 | OK | derived:network (hw + pobocze utwardzone) |
| bialystok-dojlidy-izabelin / bialystok-dojlidy-gorne | w977514049 tertiary (trasa) | pobocze P | krawężnik | krawężnik | — | OK | derived:network (assign_sides, 2. przebieg) |
| bialystok-dojlidy-izabelin / bialystok-dojlidy-gorne | w977514049 tertiary (trasa) | krawędź asfaltu L [m od osi] | 3 | 3 | 0 | OK | derived:network (hw + pobocze utwardzone) |
| bialystok-dojlidy-izabelin / bialystok-dojlidy-gorne | w977514049 tertiary (trasa) | pobocze L | krawężnik | krawężnik | — | OK | derived:network (assign_sides, 2. przebieg) |
| bialystok-dojlidy-izabelin / bialystok-dojlidy-gorne | w977514049 tertiary (trasa) | oświetlenie | reguła klasy | reguła klasy | — | OK | derived:network |
| bialystok-dojlidy-izabelin / bialystok-dojlidy-gorne | w977514049 tertiary (trasa) | wys. terenu w osi Z [m] | 156.71 | 156.71 | 0 | OK | graph:z_terrain (NMT wave-offline-nmt-bialystok-dojlidy-izabelin) / graph:z_terrain (NMT wave-offline-nmt-bialystok-dojlidy-gorne) |
| bialystok-dojlidy-izabelin / bialystok-dojlidy-gorne | w977514049 tertiary (trasa) | szer. jezdni ostatni build [m] | 6 | — | — | N/D | generated:roads_qa / brak łańcucha w roads_qa |
| bialystok-dojlidy-izabelin / bialystok-dojlidy-gorne | w977514049 tertiary (trasa) | położenie osi na szwie [m] | (781067.00, 588332.80) | (781067.00, 588332.80) | 0 | OK | derived:network |
| bialystok-dojlidy-izabelin / bialystok-krywlany-olmonty | w1390698138 tertiary (trasa) | szerokość jezdni [m] | 6 | 6 | 0 | OK | derived:network |
| bialystok-dojlidy-izabelin / bialystok-krywlany-olmonty | w1390698138 tertiary (trasa) | pasy × szer. pasa [m] | 2 × 3.00 | 2 × 3.00 | — | OK | derived:network |
| bialystok-dojlidy-izabelin / bialystok-krywlany-olmonty | w1390698138 tertiary (trasa) | opaska (edge_strip) [m] | 0 | 0 | 0 | OK | derived:network |
| bialystok-dojlidy-izabelin / bialystok-krywlany-olmonty | w1390698138 tertiary (trasa) | rozstaw linii krawędziowych [m] | — | — | — | OK | derived:network |
| bialystok-dojlidy-izabelin / bialystok-krywlany-olmonty | w1390698138 tertiary (trasa) | szer. linii krawędziowej [m] | — | — | — | OK | derived:network |
| bialystok-dojlidy-izabelin / bialystok-krywlany-olmonty | w1390698138 tertiary (trasa) | linia krawędziowa L | brak | brak | — | OK | derived:network |
| bialystok-dojlidy-izabelin / bialystok-krywlany-olmonty | w1390698138 tertiary (trasa) | linia krawędziowa P | brak | brak | — | OK | derived:network |
| bialystok-dojlidy-izabelin / bialystok-krywlany-olmonty | w1390698138 tertiary (trasa) | linia środkowa | P-1b przerywana (2/4) | P-1b przerywana (2/4) | — | OK | derived:network |
| bialystok-dojlidy-izabelin / bialystok-krywlany-olmonty | w1390698138 tertiary (trasa) | krawędź asfaltu P [m od osi] | 3 | 3 | 0 | OK | derived:network (hw + pobocze utwardzone) |
| bialystok-dojlidy-izabelin / bialystok-krywlany-olmonty | w1390698138 tertiary (trasa) | pobocze P | krawężnik | krawężnik | — | OK | derived:network (assign_sides, 2. przebieg) |
| bialystok-dojlidy-izabelin / bialystok-krywlany-olmonty | w1390698138 tertiary (trasa) | krawędź asfaltu L [m od osi] | 3 | 3 | 0 | OK | derived:network (hw + pobocze utwardzone) |
| bialystok-dojlidy-izabelin / bialystok-krywlany-olmonty | w1390698138 tertiary (trasa) | pobocze L | krawężnik | krawężnik | — | OK | derived:network (assign_sides, 2. przebieg) |
| bialystok-dojlidy-izabelin / bialystok-krywlany-olmonty | w1390698138 tertiary (trasa) | oświetlenie | reguła klasy | reguła klasy | — | OK | derived:network |
| bialystok-dojlidy-izabelin / bialystok-krywlany-olmonty | w1390698138 tertiary (trasa) | wys. terenu w osi Z [m] | 145.42 | 145.42 | 0 | OK | graph:z_terrain (NMT wave-offline-nmt-bialystok-dojlidy-izabelin) / graph:z_terrain (NMT wave-offline-nmt-bialystok-krywlany-olmonty) |
| bialystok-dojlidy-izabelin / bialystok-krywlany-olmonty | w1390698138 tertiary (trasa) | szer. jezdni ostatni build [m] | 6 | 6 | 0 | OK | generated:roads_qa |
| bialystok-dojlidy-izabelin / bialystok-krywlany-olmonty | w1390698138 tertiary (trasa) | położenie osi na szwie [m] | (779019.00, 587946.30) | (779019.00, 587946.30) | 0 | OK | derived:network |
