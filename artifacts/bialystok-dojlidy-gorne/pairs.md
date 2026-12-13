## Szwy — podsumowanie

| para | szew | dróg | na trasie | FAIL | UWAGA | PRZEJŚCIE |
|---|---|---|---|---|---|---|
| bialystok-dojlidy-gorne / bialystok-dojlidy-kolonia | y = 589055 | 7 | 0 | 0 | 0 | 0 |
| bialystok-dojlidy-gorne / bialystok-dojlidy-zabludowska | x = 783115 | 5 | 0 | 0 | 0 | 1 |
| bialystok-dojlidy-gorne / bialystok-dojlidy-izabelin | x = 781067 | 5 | 1 | 0 | 0 | 1 |
| bialystok-dojlidy-gorne / bialystok-dojlidy-solniczki | y = 587007 | 13 | 1 | 0 | 0 | 1 |

## FAIL / UWAGA / PRZEJŚCIE

| para | droga / id | parametr | lewa | prawa | Δ | wynik | źródło |
|---|---|---|---|---|---|---|---|
| bialystok-dojlidy-gorne / bialystok-dojlidy-zabludowska | w538815014 residential | przejście szerokości (ADR 0275) | jezdnia 6.00 → 6.00 m na 0.3 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | jezdnia 6.00 → 6.00 m na 0.3 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | 0.25 | PRZEJŚCIE | derived:seam_taper — przekroje nominalne różnią się (największy skok krawędzi 0.250 m); krzywa S 0.7 m, połowa w każdym kaflu |
| bialystok-dojlidy-gorne / bialystok-dojlidy-izabelin | w208415200 tertiary | przejście szerokości (ADR 0275) | jezdnia 6.00 → 6.00 m na 12.5 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | jezdnia 6.00 → 6.00 m na 12.5 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | 0.25 | PRZEJŚCIE | derived:seam_taper — przekroje nominalne różnią się (największy skok krawędzi 0.250 m); krzywa S 25.0 m, połowa w każdym kaflu |
| bialystok-dojlidy-gorne / bialystok-dojlidy-solniczki | w926385511 residential | przejście szerokości (ADR 0275) | jezdnia 6.00 → 6.00 m na 12.5 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | jezdnia 6.00 → 6.00 m na 12.5 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | 0.25 | PRZEJŚCIE | derived:seam_taper — przekroje nominalne różnią się (największy skok krawędzi 0.250 m); krzywa S 25.0 m, połowa w każdym kaflu |

## Drogi trasy — wszystkie parametry

| para | droga / id | parametr | lewa | prawa | Δ | wynik | źródło |
|---|---|---|---|---|---|---|---|
| bialystok-dojlidy-gorne / bialystok-dojlidy-izabelin | w977514049 tertiary (trasa) | szerokość jezdni [m] | 6 | 6 | 0 | OK | derived:network |
| bialystok-dojlidy-gorne / bialystok-dojlidy-izabelin | w977514049 tertiary (trasa) | pasy × szer. pasa [m] | 2 × 3.00 | 2 × 3.00 | — | OK | derived:network |
| bialystok-dojlidy-gorne / bialystok-dojlidy-izabelin | w977514049 tertiary (trasa) | opaska (edge_strip) [m] | 0 | 0 | 0 | OK | derived:network |
| bialystok-dojlidy-gorne / bialystok-dojlidy-izabelin | w977514049 tertiary (trasa) | rozstaw linii krawędziowych [m] | — | — | — | OK | derived:network |
| bialystok-dojlidy-gorne / bialystok-dojlidy-izabelin | w977514049 tertiary (trasa) | szer. linii krawędziowej [m] | — | — | — | OK | derived:network |
| bialystok-dojlidy-gorne / bialystok-dojlidy-izabelin | w977514049 tertiary (trasa) | linia krawędziowa L | brak | brak | — | OK | derived:network |
| bialystok-dojlidy-gorne / bialystok-dojlidy-izabelin | w977514049 tertiary (trasa) | linia krawędziowa P | brak | brak | — | OK | derived:network |
| bialystok-dojlidy-gorne / bialystok-dojlidy-izabelin | w977514049 tertiary (trasa) | linia środkowa | P-1b przerywana (2/4) | P-1b przerywana (2/4) | — | OK | derived:network |
| bialystok-dojlidy-gorne / bialystok-dojlidy-izabelin | w977514049 tertiary (trasa) | krawędź asfaltu P [m od osi] | 3 | 3 | 0 | OK | derived:network (hw + pobocze utwardzone) |
| bialystok-dojlidy-gorne / bialystok-dojlidy-izabelin | w977514049 tertiary (trasa) | pobocze P | krawężnik | krawężnik | — | OK | derived:network (assign_sides, 2. przebieg) |
| bialystok-dojlidy-gorne / bialystok-dojlidy-izabelin | w977514049 tertiary (trasa) | krawędź asfaltu L [m od osi] | 3 | 3 | 0 | OK | derived:network (hw + pobocze utwardzone) |
| bialystok-dojlidy-gorne / bialystok-dojlidy-izabelin | w977514049 tertiary (trasa) | pobocze L | krawężnik | krawężnik | — | OK | derived:network (assign_sides, 2. przebieg) |
| bialystok-dojlidy-gorne / bialystok-dojlidy-izabelin | w977514049 tertiary (trasa) | oświetlenie | reguła klasy | reguła klasy | — | OK | derived:network |
| bialystok-dojlidy-gorne / bialystok-dojlidy-izabelin | w977514049 tertiary (trasa) | wys. terenu w osi Z [m] | 156.71 | 156.71 | 0 | OK | graph:z_terrain (NMT wave-offline-nmt-bialystok-dojlidy-gorne) / graph:z_terrain (NMT wave-offline-nmt-bialystok-dojlidy-izabelin) |
| bialystok-dojlidy-gorne / bialystok-dojlidy-izabelin | w977514049 tertiary (trasa) | szer. jezdni ostatni build [m] | 6 | — | — | N/D | generated:roads_qa / brak łańcucha w roads_qa |
| bialystok-dojlidy-gorne / bialystok-dojlidy-izabelin | w977514049 tertiary (trasa) | położenie osi na szwie [m] | (781067.00, 588332.80) | (781067.00, 588332.80) | 0 | OK | derived:network |
| bialystok-dojlidy-gorne / bialystok-dojlidy-solniczki | w256316807 tertiary (trasa) | szerokość jezdni [m] | 6 | 6 | 0 | OK | derived:network |
| bialystok-dojlidy-gorne / bialystok-dojlidy-solniczki | w256316807 tertiary (trasa) | pasy × szer. pasa [m] | 2 × 3.00 | 2 × 3.00 | — | OK | derived:network |
| bialystok-dojlidy-gorne / bialystok-dojlidy-solniczki | w256316807 tertiary (trasa) | opaska (edge_strip) [m] | 0 | 0 | 0 | OK | derived:network |
| bialystok-dojlidy-gorne / bialystok-dojlidy-solniczki | w256316807 tertiary (trasa) | rozstaw linii krawędziowych [m] | — | — | — | OK | derived:network |
| bialystok-dojlidy-gorne / bialystok-dojlidy-solniczki | w256316807 tertiary (trasa) | szer. linii krawędziowej [m] | — | — | — | OK | derived:network |
| bialystok-dojlidy-gorne / bialystok-dojlidy-solniczki | w256316807 tertiary (trasa) | linia krawędziowa L | brak | brak | — | OK | derived:network |
| bialystok-dojlidy-gorne / bialystok-dojlidy-solniczki | w256316807 tertiary (trasa) | linia krawędziowa P | brak | brak | — | OK | derived:network |
| bialystok-dojlidy-gorne / bialystok-dojlidy-solniczki | w256316807 tertiary (trasa) | linia środkowa | P-1b przerywana (2/4) | P-1b przerywana (2/4) | — | OK | derived:network |
| bialystok-dojlidy-gorne / bialystok-dojlidy-solniczki | w256316807 tertiary (trasa) | krawędź asfaltu P [m od osi] | 3 | 3 | 0 | OK | derived:network (hw + pobocze utwardzone) |
| bialystok-dojlidy-gorne / bialystok-dojlidy-solniczki | w256316807 tertiary (trasa) | pobocze P | krawężnik + chodnik 2.00 | krawężnik + chodnik 2.00 | — | OK | derived:network (assign_sides, 2. przebieg) |
| bialystok-dojlidy-gorne / bialystok-dojlidy-solniczki | w256316807 tertiary (trasa) | krawędź asfaltu L [m od osi] | 3 | 3 | 0 | OK | derived:network (hw + pobocze utwardzone) |
| bialystok-dojlidy-gorne / bialystok-dojlidy-solniczki | w256316807 tertiary (trasa) | pobocze L | krawężnik | krawężnik | — | OK | derived:network (assign_sides, 2. przebieg) |
| bialystok-dojlidy-gorne / bialystok-dojlidy-solniczki | w256316807 tertiary (trasa) | oświetlenie | reguła klasy | reguła klasy | — | OK | derived:network |
| bialystok-dojlidy-gorne / bialystok-dojlidy-solniczki | w256316807 tertiary (trasa) | wys. terenu w osi Z [m] | 155.95 | 155.95 | 0 | OK | graph:z_terrain (NMT wave-offline-nmt-bialystok-dojlidy-gorne) / graph:z_terrain (NMT wave-offline-nmt-bialystok-dojlidy-solniczki) |
| bialystok-dojlidy-gorne / bialystok-dojlidy-solniczki | w256316807 tertiary (trasa) | szer. jezdni ostatni build [m] | 6 | — | — | N/D | generated:roads_qa / brak łańcucha w roads_qa |
| bialystok-dojlidy-gorne / bialystok-dojlidy-solniczki | w256316807 tertiary (trasa) | położenie osi na szwie [m] | (781711.55, 587007.00) | (781711.55, 587007.00) | 0 | OK | derived:network |
