## Szwy — podsumowanie

| para | szew | dróg | na trasie | FAIL | UWAGA | PRZEJŚCIE |
|---|---|---|---|---|---|---|
| bialystok-starosielce-zachod / dw669-starosielce | x = 772875 | 18 | 1 | 1 | 0 | 1 |

## FAIL / UWAGA / PRZEJŚCIE

| para | droga / id | parametr | lewa | prawa | Δ | wynik | źródło |
|---|---|---|---|---|---|---|---|
| bialystok-starosielce-zachod / dw669-starosielce | w37732639 residential | wys. terenu w osi Z [m] | 144.71 | 144.59 | -0.12 | FAIL | graph:z_terrain (NMT wave-offline-nmt-bialystok-starosielce-zachod) / graph:z_terrain (NMT wave-offline-nmt-dw669-starosielce) |
| bialystok-starosielce-zachod / dw669-starosielce | w241714230 living_street | przejście szerokości (ADR 0275) | jezdnia 5.50 → 5.50 m na 12.5 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | jezdnia 5.50 → 5.50 m na 12.5 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | 0.25 | PRZEJŚCIE | derived:seam_taper — przekroje nominalne różnią się (największy skok krawędzi 0.250 m); krzywa S 25.0 m, połowa w każdym kaflu |

## Drogi trasy — wszystkie parametry

| para | droga / id | parametr | lewa | prawa | Δ | wynik | źródło |
|---|---|---|---|---|---|---|---|
| bialystok-starosielce-zachod / dw669-starosielce | w345701669 tertiary (trasa) | szerokość jezdni [m] | 6.5 | 6.5 | 0 | OK | derived:network |
| bialystok-starosielce-zachod / dw669-starosielce | w345701669 tertiary (trasa) | pasy × szer. pasa [m] | 2 × 3.25 | 2 × 3.25 | — | OK | derived:network |
| bialystok-starosielce-zachod / dw669-starosielce | w345701669 tertiary (trasa) | opaska (edge_strip) [m] | 0 | 0 | 0 | OK | derived:network |
| bialystok-starosielce-zachod / dw669-starosielce | w345701669 tertiary (trasa) | rozstaw linii krawędziowych [m] | — | — | — | OK | derived:network |
| bialystok-starosielce-zachod / dw669-starosielce | w345701669 tertiary (trasa) | szer. linii krawędziowej [m] | — | — | — | OK | derived:network |
| bialystok-starosielce-zachod / dw669-starosielce | w345701669 tertiary (trasa) | linia krawędziowa L | brak | brak | — | OK | derived:network |
| bialystok-starosielce-zachod / dw669-starosielce | w345701669 tertiary (trasa) | linia krawędziowa P | brak | brak | — | OK | derived:network |
| bialystok-starosielce-zachod / dw669-starosielce | w345701669 tertiary (trasa) | linia środkowa | P-1b przerywana (2/4) | P-1b przerywana (2/4) | — | OK | derived:network |
| bialystok-starosielce-zachod / dw669-starosielce | w345701669 tertiary (trasa) | krawędź asfaltu P [m od osi] | 3.25 | 3.25 | 0 | OK | derived:network (hw + pobocze utwardzone) |
| bialystok-starosielce-zachod / dw669-starosielce | w345701669 tertiary (trasa) | pobocze P | krawężnik + chodnik 2.00 | krawężnik + chodnik 2.00 | — | OK | derived:network (assign_sides, 2. przebieg) |
| bialystok-starosielce-zachod / dw669-starosielce | w345701669 tertiary (trasa) | krawędź asfaltu L [m od osi] | 3.25 | 3.25 | 0 | OK | derived:network (hw + pobocze utwardzone) |
| bialystok-starosielce-zachod / dw669-starosielce | w345701669 tertiary (trasa) | pobocze L | krawężnik + chodnik 2.00 | krawężnik + chodnik 2.00 | — | OK | derived:network (assign_sides, 2. przebieg) |
| bialystok-starosielce-zachod / dw669-starosielce | w345701669 tertiary (trasa) | oświetlenie | reguła klasy | reguła klasy | — | OK | derived:network |
| bialystok-starosielce-zachod / dw669-starosielce | w345701669 tertiary (trasa) | wys. terenu w osi Z [m] | 142.76 | 142.76 | 0 | OK | graph:z_terrain (NMT wave-offline-nmt-bialystok-starosielce-zachod) / graph:z_terrain (NMT wave-offline-nmt-dw669-starosielce) |
| bialystok-starosielce-zachod / dw669-starosielce | w345701669 tertiary (trasa) | szer. jezdni ostatni build [m] | 6.5 | 6.5 | 0 | OK | generated:roads_qa |
| bialystok-starosielce-zachod / dw669-starosielce | w345701669 tertiary (trasa) | położenie osi na szwie [m] | (772875.00, 592663.40) | (772875.00, 592663.40) | 0 | OK | derived:network |
