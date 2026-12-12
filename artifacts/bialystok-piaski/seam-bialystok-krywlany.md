## Szwy — podsumowanie

| para | szew | dróg | na trasie | FAIL | UWAGA | PRZEJŚCIE |
|---|---|---|---|---|---|---|
| bialystok-piaski / bialystok-krywlany | y = 591103 | 8 | 1 | 0 | 0 | 5 |

## FAIL / UWAGA / PRZEJŚCIE

| para | droga / id | parametr | lewa | prawa | Δ | wynik | źródło |
|---|---|---|---|---|---|---|---|
| bialystok-piaski / bialystok-krywlany | w86040771 residential | przejście szerokości (ADR 0275) | jezdnia 8.58 → 8.79 m na 10.4 m | jezdnia 9.00 → 8.79 m na 10.4 m | 0.208 | PRZEJŚCIE | derived:seam_taper — przekroje nominalne różnią się (największy skok krawędzi 0.208 m); krzywa S 20.9 m, połowa w każdym kaflu |
| bialystok-piaski / bialystok-krywlany | w225781704 residential | szer. jezdni ostatni build [m] | 6.5 | 5.5 | -1 | PRZEJŚCIE | generated:roads_qa — szerokości sekcji (nominalne) — różnicę niesie przejście ADR 0275 |
| bialystok-piaski / bialystok-krywlany | w225781704 residential | przejście szerokości (ADR 0275) | jezdnia 6.50 → 6.00 m na 37.5 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | jezdnia 5.50 → 6.00 m na 37.5 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | 0.75 | PRZEJŚCIE | derived:seam_taper — przekroje nominalne różnią się (największy skok krawędzi 0.750 m); krzywa S 75.0 m, połowa w każdym kaflu |
| bialystok-piaski / bialystok-krywlany | w323654927 service | szer. jezdni ostatni build [m] | 4.25 | 3.75 | -0.5 | PRZEJŚCIE | generated:roads_qa — szerokości sekcji (nominalne) — różnicę niesie przejście ADR 0275 |
| bialystok-piaski / bialystok-krywlany | w323654927 service | przejście szerokości (ADR 0275) | jezdnia 4.25 → 4.00 m na 12.5 m | jezdnia 3.75 → 4.00 m na 12.5 m | 0.25 | PRZEJŚCIE | derived:seam_taper — przekroje nominalne różnią się (największy skok krawędzi 0.250 m); krzywa S 25.0 m, połowa w każdym kaflu |

## Drogi trasy — wszystkie parametry

| para | droga / id | parametr | lewa | prawa | Δ | wynik | źródło |
|---|---|---|---|---|---|---|---|
| bialystok-piaski / bialystok-krywlany | w1019693866 tertiary (trasa) | szerokość jezdni [m] | 6.5 | 6.5 | 0 | OK | derived:network |
| bialystok-piaski / bialystok-krywlany | w1019693866 tertiary (trasa) | pasy × szer. pasa [m] | 2 × 3.25 | 2 × 3.25 | — | OK | derived:network |
| bialystok-piaski / bialystok-krywlany | w1019693866 tertiary (trasa) | opaska (edge_strip) [m] | 0 | 0 | 0 | OK | derived:network |
| bialystok-piaski / bialystok-krywlany | w1019693866 tertiary (trasa) | rozstaw linii krawędziowych [m] | — | — | — | OK | derived:network |
| bialystok-piaski / bialystok-krywlany | w1019693866 tertiary (trasa) | szer. linii krawędziowej [m] | — | — | — | OK | derived:network |
| bialystok-piaski / bialystok-krywlany | w1019693866 tertiary (trasa) | linia krawędziowa L | brak | brak | — | OK | derived:network |
| bialystok-piaski / bialystok-krywlany | w1019693866 tertiary (trasa) | linia krawędziowa P | brak | brak | — | OK | derived:network |
| bialystok-piaski / bialystok-krywlany | w1019693866 tertiary (trasa) | linia środkowa | P-1b przerywana (2/4) | P-1b przerywana (2/4) | — | OK | derived:network |
| bialystok-piaski / bialystok-krywlany | w1019693866 tertiary (trasa) | krawędź asfaltu P [m od osi] | 3.25 | 3.25 | 0 | OK | derived:network (hw + pobocze utwardzone) |
| bialystok-piaski / bialystok-krywlany | w1019693866 tertiary (trasa) | pobocze P | krawężnik | krawężnik | — | OK | derived:network (assign_sides, 2. przebieg) |
| bialystok-piaski / bialystok-krywlany | w1019693866 tertiary (trasa) | krawędź asfaltu L [m od osi] | 3.25 | 3.25 | 0 | OK | derived:network (hw + pobocze utwardzone) |
| bialystok-piaski / bialystok-krywlany | w1019693866 tertiary (trasa) | pobocze L | krawężnik | krawężnik | — | OK | derived:network (assign_sides, 2. przebieg) |
| bialystok-piaski / bialystok-krywlany | w1019693866 tertiary (trasa) | oświetlenie | reguła klasy | reguła klasy | — | OK | derived:network |
| bialystok-piaski / bialystok-krywlany | w1019693866 tertiary (trasa) | wys. terenu w osi Z [m] | 151.38 | 151.38 | 0 | OK | graph:z_terrain (NMT wave-offline-nmt-bialystok-piaski) / graph:z_terrain (NMT gugik-nmt-2025-bialystok-krywlany) |
| bialystok-piaski / bialystok-krywlany | w1019693866 tertiary (trasa) | szer. jezdni ostatni build [m] | 6.5 | 6.5 | 0 | OK | generated:roads_qa |
| bialystok-piaski / bialystok-krywlany | w1019693866 tertiary (trasa) | położenie osi na szwie [m] | (777926.88, 591103.00) | (777926.88, 591103.00) | 0 | OK | derived:network |
