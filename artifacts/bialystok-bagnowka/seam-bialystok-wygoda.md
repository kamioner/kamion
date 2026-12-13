## Szwy — podsumowanie

| para | szew | dróg | na trasie | FAIL | UWAGA | PRZEJŚCIE |
|---|---|---|---|---|---|---|
| bialystok-bagnowka / bialystok-wygoda | x = 781067 | 23 | 1 | 0 | 0 | 3 |

## FAIL / UWAGA / PRZEJŚCIE

| para | droga / id | parametr | lewa | prawa | Δ | wynik | źródło |
|---|---|---|---|---|---|---|---|
| bialystok-bagnowka / bialystok-wygoda | w207654824 residential | szer. jezdni ostatni build [m] | 6 | 5.5 | -0.5 | PRZEJŚCIE | generated:roads_qa — szerokości sekcji (nominalne) — różnicę niesie przejście ADR 0275 |
| bialystok-bagnowka / bialystok-wygoda | w207654824 residential | przejście szerokości (ADR 0275) | jezdnia 6.00 → 5.75 m na 12.5 m | jezdnia 5.50 → 5.75 m na 12.5 m | 0.25 | PRZEJŚCIE | derived:seam_taper — przekroje nominalne różnią się (największy skok krawędzi 0.250 m); krzywa S 25.0 m, połowa w każdym kaflu |
| bialystok-bagnowka / bialystok-wygoda | w926385524 residential | przejście szerokości (ADR 0275) | jezdnia 6.00 → 6.00 m na 12.5 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | jezdnia 6.00 → 6.00 m na 12.5 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | 0.25 | PRZEJŚCIE | derived:seam_taper — przekroje nominalne różnią się (największy skok krawędzi 0.250 m); krzywa S 25.0 m, połowa w każdym kaflu |

## Drogi trasy — wszystkie parametry

| para | droga / id | parametr | lewa | prawa | Δ | wynik | źródło |
|---|---|---|---|---|---|---|---|
| bialystok-bagnowka / bialystok-wygoda | w249688956 tertiary (trasa) | szerokość jezdni [m] | 7.5 | 7.5 | 0 | OK | derived:network |
| bialystok-bagnowka / bialystok-wygoda | w249688956 tertiary (trasa) | pasy × szer. pasa [m] | 2 × 3.75 | 2 × 3.75 | — | OK | derived:network |
| bialystok-bagnowka / bialystok-wygoda | w249688956 tertiary (trasa) | opaska (edge_strip) [m] | 0 | 0 | 0 | OK | derived:network |
| bialystok-bagnowka / bialystok-wygoda | w249688956 tertiary (trasa) | rozstaw linii krawędziowych [m] | — | — | — | OK | derived:network |
| bialystok-bagnowka / bialystok-wygoda | w249688956 tertiary (trasa) | szer. linii krawędziowej [m] | — | — | — | OK | derived:network |
| bialystok-bagnowka / bialystok-wygoda | w249688956 tertiary (trasa) | linia krawędziowa L | brak | brak | — | OK | derived:network |
| bialystok-bagnowka / bialystok-wygoda | w249688956 tertiary (trasa) | linia krawędziowa P | brak | brak | — | OK | derived:network |
| bialystok-bagnowka / bialystok-wygoda | w249688956 tertiary (trasa) | linia środkowa | P-1b przerywana (2/4) | P-1b przerywana (2/4) | — | OK | derived:network |
| bialystok-bagnowka / bialystok-wygoda | w249688956 tertiary (trasa) | krawędź asfaltu P [m od osi] | 3.75 | 3.75 | 0 | OK | derived:network (hw + pobocze utwardzone) |
| bialystok-bagnowka / bialystok-wygoda | w249688956 tertiary (trasa) | pobocze P | krawężnik + chodnik 2.00 | krawężnik + chodnik 2.00 | — | OK | derived:network (assign_sides, 2. przebieg) |
| bialystok-bagnowka / bialystok-wygoda | w249688956 tertiary (trasa) | krawędź asfaltu L [m od osi] | 3.75 | 3.75 | 0 | OK | derived:network (hw + pobocze utwardzone) |
| bialystok-bagnowka / bialystok-wygoda | w249688956 tertiary (trasa) | pobocze L | krawężnik + chodnik 2.00 | krawężnik + chodnik 2.00 | — | OK | derived:network (assign_sides, 2. przebieg) |
| bialystok-bagnowka / bialystok-wygoda | w249688956 tertiary (trasa) | oświetlenie | reguła klasy | reguła klasy | — | OK | derived:network |
| bialystok-bagnowka / bialystok-wygoda | w249688956 tertiary (trasa) | wys. terenu w osi Z [m] | 151.46 | — | — | N/D | graph:z_terrain (NMT wave-offline-nmt-bialystok-bagnowka) / brak (z_terrain = null na krawędzi S/E kafla; NMT gugik-nmt-2025-bialystok-wygoda) — Y drogi nie ma w generated/*.json (chunki glb w Data/raw); z_terrain tylko po jednej stronie. Różne roczniki NMT (? / 2025): możliwy skok terenu ≤ 0,5 m (ADR 0214) |
| bialystok-bagnowka / bialystok-wygoda | w249688956 tertiary (trasa) | szer. jezdni ostatni build [m] | 7.5 | 7.5 | 0 | OK | generated:roads_qa |
| bialystok-bagnowka / bialystok-wygoda | w249688956 tertiary (trasa) | położenie osi na szwie [m] | (781067.00, 595262.24) | (781067.00, 595262.24) | 0 | OK | derived:network |
