## Szwy — podsumowanie

| para | szew | dróg | na trasie | FAIL | UWAGA | PRZEJŚCIE |
|---|---|---|---|---|---|---|
| bialystok-dojlidy-stoczni / bialystok-dojlidy-kolonia | x = 783115 | 8 | 1 | 0 | 0 | 2 |

## FAIL / UWAGA / PRZEJŚCIE

| para | droga / id | parametr | lewa | prawa | Δ | wynik | źródło |
|---|---|---|---|---|---|---|---|
| bialystok-dojlidy-stoczni / bialystok-dojlidy-kolonia | w210488456 trunk (trasa) | przejście szerokości (ADR 0275) | jezdnia 9.00 → 9.00 m na 5.7 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | jezdnia 9.00 → 9.00 m na 5.7 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | 0.25 | PRZEJŚCIE | derived:seam_taper — przekroje nominalne różnią się (największy skok krawędzi 0.250 m); krzywa S 11.4 m, połowa w każdym kaflu |
| bialystok-dojlidy-stoczni / bialystok-dojlidy-kolonia | w959224361 service | przejście szerokości (ADR 0275) | jezdnia 5.43 → 5.47 m na 5.4 m; oś do środka między osiami nominalnymi (odsunięcie 0.034 m, np. D94) | jezdnia 5.50 → 5.47 m na 5.4 m; oś do środka między osiami nominalnymi (odsunięcie 0.034 m, np. D94) | 0.068 | PRZEJŚCIE | derived:seam_taper — przekroje nominalne różnią się (największy skok krawędzi 0.068 m); krzywa S 10.7 m, połowa w każdym kaflu |

## Drogi trasy — wszystkie parametry

| para | droga / id | parametr | lewa | prawa | Δ | wynik | źródło |
|---|---|---|---|---|---|---|---|
| bialystok-dojlidy-stoczni / bialystok-dojlidy-kolonia | w210488456 trunk (trasa) | szerokość jezdni [m] | 9 | 9 | 0 | OK | derived:network |
| bialystok-dojlidy-stoczni / bialystok-dojlidy-kolonia | w210488456 trunk (trasa) | pasy × szer. pasa [m] | 2 × 4.00 | 2 × 4.00 | — | OK | derived:network |
| bialystok-dojlidy-stoczni / bialystok-dojlidy-kolonia | w210488456 trunk (trasa) | opaska (edge_strip) [m] | 0.5 | 0.5 | 0 | OK | derived:network |
| bialystok-dojlidy-stoczni / bialystok-dojlidy-kolonia | w210488456 trunk (trasa) | rozstaw linii krawędziowych [m] | 8.24 | 8.24 | 0 | OK | derived:network |
| bialystok-dojlidy-stoczni / bialystok-dojlidy-kolonia | w210488456 trunk (trasa) | szer. linii krawędziowej [m] | 0.24 | 0.24 | 0 | OK | derived:network |
| bialystok-dojlidy-stoczni / bialystok-dojlidy-kolonia | w210488456 trunk (trasa) | linia krawędziowa L | ciągła | ciągła | — | OK | derived:network |
| bialystok-dojlidy-stoczni / bialystok-dojlidy-kolonia | w210488456 trunk (trasa) | linia krawędziowa P | ciągła | ciągła | — | OK | derived:network |
| bialystok-dojlidy-stoczni / bialystok-dojlidy-kolonia | w210488456 trunk (trasa) | linia środkowa | P-1b przerywana (2/4) | P-1b przerywana (2/4) | — | OK | derived:network |
| bialystok-dojlidy-stoczni / bialystok-dojlidy-kolonia | w210488456 trunk (trasa) | krawędź asfaltu P [m od osi] | 4.5 | 4.5 | 0 | OK | derived:network (hw + pobocze utwardzone) |
| bialystok-dojlidy-stoczni / bialystok-dojlidy-kolonia | w210488456 trunk (trasa) | pobocze P | krawężnik | krawężnik | — | OK | derived:network (assign_sides, 2. przebieg) |
| bialystok-dojlidy-stoczni / bialystok-dojlidy-kolonia | w210488456 trunk (trasa) | krawędź asfaltu L [m od osi] | 4.5 | 4.5 | 0 | OK | derived:network (hw + pobocze utwardzone) |
| bialystok-dojlidy-stoczni / bialystok-dojlidy-kolonia | w210488456 trunk (trasa) | pobocze L | krawężnik | krawężnik | — | OK | derived:network (assign_sides, 2. przebieg) |
| bialystok-dojlidy-stoczni / bialystok-dojlidy-kolonia | w210488456 trunk (trasa) | oświetlenie | reguła klasy | reguła klasy | — | OK | derived:network |
| bialystok-dojlidy-stoczni / bialystok-dojlidy-kolonia | w210488456 trunk (trasa) | wys. terenu w osi Z [m] | 144.4 | 144.4 | 0 | OK | graph:z_terrain (NMT wave-offline-nmt-bialystok-dojlidy-stoczni) / graph:z_terrain (NMT wave-offline-nmt-bialystok-dojlidy-kolonia) |
| bialystok-dojlidy-stoczni / bialystok-dojlidy-kolonia | w210488456 trunk (trasa) | szer. jezdni ostatni build [m] | 9 | 9 | 0 | OK | generated:roads_qa |
| bialystok-dojlidy-stoczni / bialystok-dojlidy-kolonia | w210488456 trunk (trasa) | przejście szerokości (ADR 0275) | jezdnia 9.00 → 9.00 m na 5.7 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | jezdnia 9.00 → 9.00 m na 5.7 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | 0.25 | PRZEJŚCIE | derived:seam_taper — przekroje nominalne różnią się (największy skok krawędzi 0.250 m); krzywa S 11.4 m, połowa w każdym kaflu |
| bialystok-dojlidy-stoczni / bialystok-dojlidy-kolonia | w210488456 trunk (trasa) | położenie osi na szwie [m] | (783115.08, 589778.59) | (783115.08, 589778.59) | 0 | OK | derived:network |
