## Szwy — podsumowanie

| para | szew | dróg | na trasie | FAIL | UWAGA | PRZEJŚCIE |
|---|---|---|---|---|---|---|
| podlaskie-090-138 / podlaskie-089-138 | x = 756491 | 6 | 1 | 0 | 0 | 2 |
| podlaskie-090-138 / podlaskie-091-138 | x = 758539 | 1 | 0 | 0 | 0 | 0 |
| podlaskie-090-138 / podlaskie-090-137 | y = 673023 | 6 | 1 | 0 | 0 | 2 |

## FAIL / UWAGA / PRZEJŚCIE

| para | droga / id | parametr | lewa | prawa | Δ | wynik | źródło |
|---|---|---|---|---|---|---|---|
| podlaskie-090-138 / podlaskie-089-138 | w278058888 tertiary | przejście szerokości (ADR 0275) | jezdnia 7.50 → 7.50 m na 12.5 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | jezdnia 7.50 → 7.50 m na 12.5 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | 0.25 | PRZEJŚCIE | derived:seam_taper — przekroje nominalne różnią się (największy skok krawędzi 0.250 m); krzywa S 25.0 m, połowa w każdym kaflu |
| podlaskie-090-138 / podlaskie-089-138 | w308195760 trunk (trasa) | przejście szerokości (ADR 0275) | jezdnia 8.50 → 8.50 m na 12.5 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | jezdnia 8.50 → 8.50 m na 12.5 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | 0.25 | PRZEJŚCIE | derived:seam_taper — przekroje nominalne różnią się (największy skok krawędzi 0.250 m); krzywa S 25.0 m, połowa w każdym kaflu |
| podlaskie-090-138 / podlaskie-090-137 | w203610621 service | szer. jezdni ostatni build [m] | 5.5 | 5 | -0.5 | PRZEJŚCIE | generated:roads_qa — szerokości sekcji (nominalne) — różnicę niesie przejście ADR 0275 |
| podlaskie-090-138 / podlaskie-090-137 | w203610621 service | przejście szerokości (ADR 0275) | jezdnia 5.50 → 5.25 m na 25.0 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | jezdnia 5.00 → 5.25 m na 25.0 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | 0.5 | PRZEJŚCIE | derived:seam_taper — przekroje nominalne różnią się (największy skok krawędzi 0.500 m); krzywa S 50.0 m, połowa w każdym kaflu |

## Drogi trasy — wszystkie parametry

| para | droga / id | parametr | lewa | prawa | Δ | wynik | źródło |
|---|---|---|---|---|---|---|---|
| podlaskie-090-138 / podlaskie-089-138 | w308195760 trunk (trasa) | szerokość jezdni [m] | 8.5 | 8.5 | 0 | OK | derived:network |
| podlaskie-090-138 / podlaskie-089-138 | w308195760 trunk (trasa) | pasy × szer. pasa [m] | 2 × 3.75 | 2 × 3.75 | — | OK | derived:network |
| podlaskie-090-138 / podlaskie-089-138 | w308195760 trunk (trasa) | opaska (edge_strip) [m] | 0.5 | 0.5 | 0 | OK | derived:network |
| podlaskie-090-138 / podlaskie-089-138 | w308195760 trunk (trasa) | rozstaw linii krawędziowych [m] | 7.74 | 7.74 | 0 | OK | derived:network |
| podlaskie-090-138 / podlaskie-089-138 | w308195760 trunk (trasa) | szer. linii krawędziowej [m] | 0.24 | 0.24 | 0 | OK | derived:network |
| podlaskie-090-138 / podlaskie-089-138 | w308195760 trunk (trasa) | linia krawędziowa L | ciągła | ciągła | — | OK | derived:network |
| podlaskie-090-138 / podlaskie-089-138 | w308195760 trunk (trasa) | linia krawędziowa P | ciągła | ciągła | — | OK | derived:network |
| podlaskie-090-138 / podlaskie-089-138 | w308195760 trunk (trasa) | linia środkowa | P-1a przerywana (4/8) | P-1a przerywana (4/8) | — | OK | derived:network |
| podlaskie-090-138 / podlaskie-089-138 | w308195760 trunk (trasa) | krawędź asfaltu P [m od osi] | 4.25 | 4.25 | 0 | OK | derived:network (hw + pobocze utwardzone) |
| podlaskie-090-138 / podlaskie-089-138 | w308195760 trunk (trasa) | pobocze P | krawężnik | krawężnik | — | OK | derived:network (assign_sides, 2. przebieg) |
| podlaskie-090-138 / podlaskie-089-138 | w308195760 trunk (trasa) | krawędź asfaltu L [m od osi] | 4.25 | 4.25 | 0 | OK | derived:network (hw + pobocze utwardzone) |
| podlaskie-090-138 / podlaskie-089-138 | w308195760 trunk (trasa) | pobocze L | krawężnik | krawężnik | — | OK | derived:network (assign_sides, 2. przebieg) |
| podlaskie-090-138 / podlaskie-089-138 | w308195760 trunk (trasa) | oświetlenie | reguła klasy | reguła klasy | — | OK | derived:network |
| podlaskie-090-138 / podlaskie-089-138 | w308195760 trunk (trasa) | wys. terenu w osi Z [m] | 130.84 | 130.84 | 0 | OK | graph:z_terrain (NMT wave-offline-nmt-podlaskie-090-138) / graph:z_terrain (NMT wave-offline-nmt-podlaskie-089-138) |
| podlaskie-090-138 / podlaskie-089-138 | w308195760 trunk (trasa) | szer. jezdni ostatni build [m] | 8.5 | 8.5 | 0 | OK | generated:roads_qa |
| podlaskie-090-138 / podlaskie-089-138 | w308195760 trunk (trasa) | przejście szerokości (ADR 0275) | jezdnia 8.50 → 8.50 m na 12.5 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | jezdnia 8.50 → 8.50 m na 12.5 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | 0.25 | PRZEJŚCIE | derived:seam_taper — przekroje nominalne różnią się (największy skok krawędzi 0.250 m); krzywa S 25.0 m, połowa w każdym kaflu |
| podlaskie-090-138 / podlaskie-089-138 | w308195760 trunk (trasa) | położenie osi na szwie [m] | (756491.06, 673502.96) | (756491.06, 673502.96) | 0 | OK | derived:network |
| podlaskie-090-138 / podlaskie-090-137 | w308195760 trunk (trasa) | szerokość jezdni [m] | 8.5 | 8.5 | 0 | OK | derived:network |
| podlaskie-090-138 / podlaskie-090-137 | w308195760 trunk (trasa) | pasy × szer. pasa [m] | 2 × 3.75 | 2 × 3.75 | — | OK | derived:network |
| podlaskie-090-138 / podlaskie-090-137 | w308195760 trunk (trasa) | opaska (edge_strip) [m] | 0.5 | 0.5 | 0 | OK | derived:network |
| podlaskie-090-138 / podlaskie-090-137 | w308195760 trunk (trasa) | rozstaw linii krawędziowych [m] | 7.74 | 7.74 | 0 | OK | derived:network |
| podlaskie-090-138 / podlaskie-090-137 | w308195760 trunk (trasa) | szer. linii krawędziowej [m] | 0.24 | 0.24 | 0 | OK | derived:network |
| podlaskie-090-138 / podlaskie-090-137 | w308195760 trunk (trasa) | linia krawędziowa L | ciągła | ciągła | — | OK | derived:network |
| podlaskie-090-138 / podlaskie-090-137 | w308195760 trunk (trasa) | linia krawędziowa P | ciągła | ciągła | — | OK | derived:network |
| podlaskie-090-138 / podlaskie-090-137 | w308195760 trunk (trasa) | linia środkowa | P-1a przerywana (4/8) | P-1a przerywana (4/8) | — | OK | derived:network |
| podlaskie-090-138 / podlaskie-090-137 | w308195760 trunk (trasa) | krawędź asfaltu L [m od osi] | 5.25 | 5.25 | 0 | OK | derived:network (hw + pobocze utwardzone) |
| podlaskie-090-138 / podlaskie-090-137 | w308195760 trunk (trasa) | pobocze L | wiejski: utw. 1,00 + grunt 0,75 + rów | wiejski: utw. 1,00 + grunt 0,75 + rów | — | OK | derived:network (assign_sides, 2. przebieg) |
| podlaskie-090-138 / podlaskie-090-137 | w308195760 trunk (trasa) | krawędź asfaltu P [m od osi] | 5.25 | 5.25 | 0 | OK | derived:network (hw + pobocze utwardzone) |
| podlaskie-090-138 / podlaskie-090-137 | w308195760 trunk (trasa) | pobocze P | wiejski: utw. 1,00 + grunt 0,75 + rów | wiejski: utw. 1,00 + grunt 0,75 + rów | — | OK | derived:network (assign_sides, 2. przebieg) |
| podlaskie-090-138 / podlaskie-090-137 | w308195760 trunk (trasa) | oświetlenie | reguła klasy | reguła klasy | — | OK | derived:network |
| podlaskie-090-138 / podlaskie-090-137 | w308195760 trunk (trasa) | wys. terenu w osi Z [m] | 126.74 | 126.74 | 0 | OK | graph:z_terrain (NMT wave-offline-nmt-podlaskie-090-138) / graph:z_terrain (NMT wave-offline-nmt-podlaskie-090-137) |
| podlaskie-090-138 / podlaskie-090-137 | w308195760 trunk (trasa) | szer. jezdni ostatni build [m] | 8.5 | 8.5 | 0 | OK | generated:roads_qa |
| podlaskie-090-138 / podlaskie-090-137 | w308195760 trunk (trasa) | położenie osi na szwie [m] | (757405.76, 673023.22) | (757405.76, 673023.22) | 0 | OK | derived:network |
