## Szwy — podsumowanie

| para | szew | dróg | na trasie | FAIL | UWAGA | PRZEJŚCIE |
|---|---|---|---|---|---|---|
| bialystok-dojlidy-kolonia / bialystok-dojlidy | x = 781067 | 9 | 1 | 0 | 0 | 4 |

## FAIL / UWAGA / PRZEJŚCIE

| para | droga / id | parametr | lewa | prawa | Δ | wynik | źródło |
|---|---|---|---|---|---|---|---|
| bialystok-dojlidy-kolonia / bialystok-dojlidy | w236885860 trunk (trasa) | szer. jezdni ostatni build [m] | 8 | 8.5 | 0.5 | PRZEJŚCIE | generated:roads_qa — szerokości sekcji (nominalne) — różnicę niesie przejście ADR 0275 |
| bialystok-dojlidy-kolonia / bialystok-dojlidy | w236885860 trunk (trasa) | przejście szerokości (ADR 0275) | jezdnia 8.00 → 8.25 m na 4.0 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | jezdnia 8.50 → 8.25 m na 4.0 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | 0.5 | PRZEJŚCIE | derived:seam_taper — przekroje nominalne różnią się (największy skok krawędzi 0.500 m); krzywa S 7.9 m, połowa w każdym kaflu |
| bialystok-dojlidy-kolonia / bialystok-dojlidy | w252328014 residential | przejście szerokości (ADR 0275) | jezdnia 6.50 → 6.50 m na 12.5 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | jezdnia 6.50 → 6.50 m na 12.5 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | 0.25 | PRZEJŚCIE | derived:seam_taper — przekroje nominalne różnią się (największy skok krawędzi 0.250 m); krzywa S 25.0 m, połowa w każdym kaflu |
| bialystok-dojlidy-kolonia / bialystok-dojlidy | w1169551412 service | przejście szerokości (ADR 0275) | jezdnia 5.50 → 5.50 m na 7.5 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | jezdnia 5.50 → 5.50 m na 7.5 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | 0.25 | PRZEJŚCIE | derived:seam_taper — przekroje nominalne różnią się (największy skok krawędzi 0.250 m); krzywa S 14.9 m, połowa w każdym kaflu |

## Drogi trasy — wszystkie parametry

| para | droga / id | parametr | lewa | prawa | Δ | wynik | źródło |
|---|---|---|---|---|---|---|---|
| bialystok-dojlidy-kolonia / bialystok-dojlidy | w236885860 trunk (trasa) | szerokość jezdni [m] | 8.25 | 8.25 | 0 | OK | derived:network |
| bialystok-dojlidy-kolonia / bialystok-dojlidy | w236885860 trunk (trasa) | pasy × szer. pasa [m] | 2 × 3.63 | 2 × 3.63 | — | OK | derived:network (lanes_follow_width: lokalnie, sekcja 3.50) / derived:network (lanes_follow_width: lokalnie, sekcja 3.75) |
| bialystok-dojlidy-kolonia / bialystok-dojlidy | w236885860 trunk (trasa) | opaska (edge_strip) [m] | 0.5 | 0.5 | 0 | OK | derived:network |
| bialystok-dojlidy-kolonia / bialystok-dojlidy | w236885860 trunk (trasa) | rozstaw linii krawędziowych [m] | 7.49 | 7.49 | 0 | OK | derived:network |
| bialystok-dojlidy-kolonia / bialystok-dojlidy | w236885860 trunk (trasa) | szer. linii krawędziowej [m] | 0.24 | 0.24 | 0 | OK | derived:network |
| bialystok-dojlidy-kolonia / bialystok-dojlidy | w236885860 trunk (trasa) | linia krawędziowa L | ciągła | ciągła | — | OK | derived:network |
| bialystok-dojlidy-kolonia / bialystok-dojlidy | w236885860 trunk (trasa) | linia krawędziowa P | ciągła | ciągła | — | OK | derived:network |
| bialystok-dojlidy-kolonia / bialystok-dojlidy | w236885860 trunk (trasa) | linia środkowa | brak | brak | — | OK | derived:network |
| bialystok-dojlidy-kolonia / bialystok-dojlidy | w236885860 trunk (trasa) | krawędź asfaltu P [m od osi] | 4.125 | 4.125 | 0 | OK | derived:network (hw + pobocze utwardzone) |
| bialystok-dojlidy-kolonia / bialystok-dojlidy | w236885860 trunk (trasa) | pobocze P | krawężnik | krawężnik | — | OK | derived:network (assign_sides, 2. przebieg) |
| bialystok-dojlidy-kolonia / bialystok-dojlidy | w236885860 trunk (trasa) | krawędź asfaltu L [m od osi] | 4.125 | 4.125 | 0 | OK | derived:network (hw + pobocze utwardzone) |
| bialystok-dojlidy-kolonia / bialystok-dojlidy | w236885860 trunk (trasa) | pobocze L | krawężnik | krawężnik | — | OK | derived:network (assign_sides, 2. przebieg) |
| bialystok-dojlidy-kolonia / bialystok-dojlidy | w236885860 trunk (trasa) | oświetlenie | reguła klasy | reguła klasy | — | OK | derived:network |
| bialystok-dojlidy-kolonia / bialystok-dojlidy | w236885860 trunk (trasa) | wys. terenu w osi Z [m] | 148.89 | — | — | N/D | graph:z_terrain (NMT wave-offline-nmt-bialystok-dojlidy-kolonia) / brak (z_terrain = null na krawędzi S/E kafla; NMT gugik-nmt-2025-bialystok-dojlidy) — Y drogi nie ma w generated/*.json (chunki glb w Data/raw); z_terrain tylko po jednej stronie. Różne roczniki NMT (? / 2025): możliwy skok terenu ≤ 0,5 m (ADR 0214) |
| bialystok-dojlidy-kolonia / bialystok-dojlidy | w236885860 trunk (trasa) | szer. jezdni ostatni build [m] | 8 | 8.5 | 0.5 | PRZEJŚCIE | generated:roads_qa — szerokości sekcji (nominalne) — różnicę niesie przejście ADR 0275 |
| bialystok-dojlidy-kolonia / bialystok-dojlidy | w236885860 trunk (trasa) | przejście szerokości (ADR 0275) | jezdnia 8.00 → 8.25 m na 4.0 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | jezdnia 8.50 → 8.25 m na 4.0 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | 0.5 | PRZEJŚCIE | derived:seam_taper — przekroje nominalne różnią się (największy skok krawędzi 0.500 m); krzywa S 7.9 m, połowa w każdym kaflu |
| bialystok-dojlidy-kolonia / bialystok-dojlidy | w236885860 trunk (trasa) | położenie osi na szwie [m] | (781066.99, 590359.56) | (781066.99, 590359.56) | 0 | OK | derived:network |
