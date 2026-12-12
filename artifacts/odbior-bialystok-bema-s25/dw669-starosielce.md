## Szwy — podsumowanie

| para | szew | dróg | na trasie | FAIL | UWAGA | PRZEJŚCIE |
|---|---|---|---|---|---|---|
| bialystok-bema / dw669-starosielce | x = 774923 | 14 | 1 | 0 | 0 | 3 |

## FAIL / UWAGA / PRZEJŚCIE

| para | droga / id | parametr | lewa | prawa | Δ | wynik | źródło |
|---|---|---|---|---|---|---|---|
| bialystok-bema / dw669-starosielce | w263565368 secondary | przejście szerokości (ADR 0275) | jezdnia 10.75 → 10.75 m na 14.6 m; oś do środka między osiami nominalnymi (odsunięcie 0.293 m, np. D94) | jezdnia 10.75 → 10.75 m na 14.6 m; oś do środka między osiami nominalnymi (odsunięcie 0.293 m, np. D94) | 0.293 | PRZEJŚCIE | derived:seam_taper — przekroje nominalne różnią się (największy skok krawędzi 0.293 m); krzywa S 29.3 m, połowa w każdym kaflu |
| bialystok-bema / dw669-starosielce | w263565369 secondary | przejście szerokości (ADR 0275) | jezdnia 10.75 → 10.75 m na 10.0 m; oś do środka między osiami nominalnymi (odsunięcie 0.191 m, np. D94) | jezdnia 10.75 → 10.75 m na 10.0 m; oś do środka między osiami nominalnymi (odsunięcie 0.191 m, np. D94) | 0.191 | PRZEJŚCIE | derived:seam_taper — przekroje nominalne różnią się (największy skok krawędzi 0.191 m); krzywa S 20.0 m, połowa w każdym kaflu |
| bialystok-bema / dw669-starosielce | w822802138 tertiary | przejście szerokości (ADR 0275) | jezdnia 7.50 → 7.54 m na 10.0 m | jezdnia 7.58 → 7.54 m na 10.0 m | 0.039 | PRZEJŚCIE | derived:seam_taper — przekroje nominalne różnią się (największy skok krawędzi 0.039 m); krzywa S 20.0 m, połowa w każdym kaflu |

## Drogi trasy — wszystkie parametry

| para | droga / id | parametr | lewa | prawa | Δ | wynik | źródło |
|---|---|---|---|---|---|---|---|
| bialystok-bema / dw669-starosielce | w234926679 secondary (trasa) | szerokość jezdni [m] | 7.5 | 7.5 | 0 | OK | derived:network |
| bialystok-bema / dw669-starosielce | w234926679 secondary (trasa) | pasy × szer. pasa [m] | 2 × 3.50 | 2 × 3.50 | — | OK | derived:network |
| bialystok-bema / dw669-starosielce | w234926679 secondary (trasa) | opaska (edge_strip) [m] | 0.25 | 0.25 | 0 | OK | derived:network |
| bialystok-bema / dw669-starosielce | w234926679 secondary (trasa) | rozstaw linii krawędziowych [m] | — | — | — | OK | derived:network |
| bialystok-bema / dw669-starosielce | w234926679 secondary (trasa) | szer. linii krawędziowej [m] | — | — | — | OK | derived:network |
| bialystok-bema / dw669-starosielce | w234926679 secondary (trasa) | linia krawędziowa L | brak | brak | — | OK | derived:network |
| bialystok-bema / dw669-starosielce | w234926679 secondary (trasa) | linia krawędziowa P | brak | brak | — | OK | derived:network |
| bialystok-bema / dw669-starosielce | w234926679 secondary (trasa) | linia środkowa | brak | brak | — | OK | derived:network |
| bialystok-bema / dw669-starosielce | w234926679 secondary (trasa) | krawędź asfaltu P [m od osi] | 3.75 | 3.75 | 0 | OK | derived:network (hw + pobocze utwardzone) |
| bialystok-bema / dw669-starosielce | w234926679 secondary (trasa) | pobocze P | krawężnik | krawężnik | — | OK | derived:network (assign_sides, 2. przebieg) |
| bialystok-bema / dw669-starosielce | w234926679 secondary (trasa) | krawędź asfaltu L [m od osi] | 4.75 | 4.75 | 0 | OK | derived:network (hw + pobocze utwardzone) |
| bialystok-bema / dw669-starosielce | w234926679 secondary (trasa) | pobocze L | wiejski: utw. 1,00 + grunt 0,75 + rów | wiejski: utw. 1,00 + grunt 0,75 + rów | — | OK | derived:network (assign_sides, 2. przebieg) |
| bialystok-bema / dw669-starosielce | w234926679 secondary (trasa) | oświetlenie | reguła klasy | reguła klasy | — | OK | derived:network |
| bialystok-bema / dw669-starosielce | w234926679 secondary (trasa) | wys. terenu w osi Z [m] | 132.48 | — | — | N/D | graph:z_terrain (NMT wave-offline-nmt-bialystok-bema) / brak (z_terrain = null na krawędzi S/E kafla; NMT wave-offline-nmt-dw669-starosielce) — Y drogi nie ma w generated/*.json (chunki glb w Data/raw); z_terrain tylko po jednej stronie. Różne roczniki NMT (? / ?): możliwy skok terenu ≤ 0,5 m (ADR 0214) |
| bialystok-bema / dw669-starosielce | w234926679 secondary (trasa) | szer. jezdni ostatni build [m] | 7.5 | 7.5 | 0 | OK | generated:roads_qa |
| bialystok-bema / dw669-starosielce | w234926679 secondary (trasa) | położenie osi na szwie [m] | (774923.18, 591848.72) | (774923.18, 591848.72) | 0 | OK | derived:network |
