## Szwy — podsumowanie

| para | szew | dróg | na trasie | FAIL | UWAGA | PRZEJŚCIE |
|---|---|---|---|---|---|---|
| bialystok-zawady-zachod / dk8-wasilkow-01 | x = 776971 | 5 | 1 | 0 | 0 | 3 |

## FAIL / UWAGA / PRZEJŚCIE

| para | droga / id | parametr | lewa | prawa | Δ | wynik | źródło |
|---|---|---|---|---|---|---|---|
| bialystok-zawady-zachod / dk8-wasilkow-01 | w99899724 trunk_link | przejście szerokości (ADR 0275) | jezdnia 5.25 → 5.25 m na 10.0 m; oś do środka między osiami nominalnymi (odsunięcie 0.125 m, np. D94) | jezdnia 5.25 → 5.25 m na 10.0 m; oś do środka między osiami nominalnymi (odsunięcie 0.125 m, np. D94) | 0.125 | PRZEJŚCIE | derived:seam_taper — przekroje nominalne różnią się (największy skok krawędzi 0.125 m); krzywa S 20.0 m, połowa w każdym kaflu |
| bialystok-zawady-zachod / dk8-wasilkow-01 | w204927487 trunk_link | przejście szerokości (ADR 0275) | jezdnia 5.25 → 5.25 m na 10.0 m; oś do środka między osiami nominalnymi (odsunięcie 0.125 m, np. D94) | jezdnia 5.25 → 5.25 m na 10.0 m; oś do środka między osiami nominalnymi (odsunięcie 0.125 m, np. D94) | 0.125 | PRZEJŚCIE | derived:seam_taper — przekroje nominalne różnią się (największy skok krawędzi 0.125 m); krzywa S 20.0 m, połowa w każdym kaflu |
| bialystok-zawady-zachod / dk8-wasilkow-01 | w1220009817 tertiary (trasa) | przejście szerokości (ADR 0275) | jezdnia 6.50 → 6.50 m na 12.5 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | jezdnia 6.50 → 6.50 m na 12.5 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | 0.25 | PRZEJŚCIE | derived:seam_taper — przekroje nominalne różnią się (największy skok krawędzi 0.250 m); krzywa S 25.0 m, połowa w każdym kaflu |

## Drogi trasy — wszystkie parametry

| para | droga / id | parametr | lewa | prawa | Δ | wynik | źródło |
|---|---|---|---|---|---|---|---|
| bialystok-zawady-zachod / dk8-wasilkow-01 | w1220009817 tertiary (trasa) | szerokość jezdni [m] | 6.5 | 6.5 | 0 | OK | derived:network |
| bialystok-zawady-zachod / dk8-wasilkow-01 | w1220009817 tertiary (trasa) | pasy × szer. pasa [m] | 2 × 3.25 | 2 × 3.25 | — | OK | derived:network |
| bialystok-zawady-zachod / dk8-wasilkow-01 | w1220009817 tertiary (trasa) | opaska (edge_strip) [m] | 0 | 0 | 0 | OK | derived:network |
| bialystok-zawady-zachod / dk8-wasilkow-01 | w1220009817 tertiary (trasa) | rozstaw linii krawędziowych [m] | — | — | — | OK | derived:network |
| bialystok-zawady-zachod / dk8-wasilkow-01 | w1220009817 tertiary (trasa) | szer. linii krawędziowej [m] | — | — | — | OK | derived:network |
| bialystok-zawady-zachod / dk8-wasilkow-01 | w1220009817 tertiary (trasa) | linia krawędziowa L | brak | brak | — | OK | derived:network |
| bialystok-zawady-zachod / dk8-wasilkow-01 | w1220009817 tertiary (trasa) | linia krawędziowa P | brak | brak | — | OK | derived:network |
| bialystok-zawady-zachod / dk8-wasilkow-01 | w1220009817 tertiary (trasa) | linia środkowa | P-1b przerywana (2/4) | P-1b przerywana (2/4) | — | OK | derived:network |
| bialystok-zawady-zachod / dk8-wasilkow-01 | w1220009817 tertiary (trasa) | krawędź asfaltu P [m od osi] | 3.25 | 3.25 | 0 | OK | derived:network (hw + pobocze utwardzone) |
| bialystok-zawady-zachod / dk8-wasilkow-01 | w1220009817 tertiary (trasa) | pobocze P | krawężnik | krawężnik | — | OK | derived:network (assign_sides, 2. przebieg) |
| bialystok-zawady-zachod / dk8-wasilkow-01 | w1220009817 tertiary (trasa) | krawędź asfaltu L [m od osi] | 3.25 | 3.25 | 0 | OK | derived:network (hw + pobocze utwardzone) |
| bialystok-zawady-zachod / dk8-wasilkow-01 | w1220009817 tertiary (trasa) | pobocze L | krawężnik | krawężnik | — | OK | derived:network (assign_sides, 2. przebieg) |
| bialystok-zawady-zachod / dk8-wasilkow-01 | w1220009817 tertiary (trasa) | oświetlenie | reguła klasy | reguła klasy | — | OK | derived:network |
| bialystok-zawady-zachod / dk8-wasilkow-01 | w1220009817 tertiary (trasa) | wys. terenu w osi Z [m] | 125.45 | 125.45 | 0 | OK | graph:z_terrain (NMT wave-offline-nmt-bialystok-zawady-zachod) / graph:z_terrain (NMT gugik-nmt-2025-dk8-wasilkow-01) |
| bialystok-zawady-zachod / dk8-wasilkow-01 | w1220009817 tertiary (trasa) | szer. jezdni ostatni build [m] | 6.5 | 6.5 | 0 | OK | generated:roads_qa |
| bialystok-zawady-zachod / dk8-wasilkow-01 | w1220009817 tertiary (trasa) | przejście szerokości (ADR 0275) | jezdnia 6.50 → 6.50 m na 12.5 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | jezdnia 6.50 → 6.50 m na 12.5 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | 0.25 | PRZEJŚCIE | derived:seam_taper — przekroje nominalne różnią się (największy skok krawędzi 0.250 m); krzywa S 25.0 m, połowa w każdym kaflu |
| bialystok-zawady-zachod / dk8-wasilkow-01 | w1220009817 tertiary (trasa) | położenie osi na szwie [m] | (776971.03, 598660.83) | (776971.03, 598660.83) | 0 | OK | derived:network |
