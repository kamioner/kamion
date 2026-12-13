## Szwy — podsumowanie

| para | szew | dróg | na trasie | FAIL | UWAGA | PRZEJŚCIE |
|---|---|---|---|---|---|---|
| bialystok-skorupy / bialystok-mickiewicza | x = 781067 | 18 | 1 | 0 | 0 | 2 |

## FAIL / UWAGA / PRZEJŚCIE

| para | droga / id | parametr | lewa | prawa | Δ | wynik | źródło |
|---|---|---|---|---|---|---|---|
| bialystok-skorupy / bialystok-mickiewicza | w180542546 residential | szer. jezdni ostatni build [m] | 6 | 6.5 | 0.5 | PRZEJŚCIE | generated:roads_qa — szerokości sekcji (nominalne) — różnicę niesie przejście ADR 0275 |
| bialystok-skorupy / bialystok-mickiewicza | w180542546 residential | przejście szerokości (ADR 0275) | jezdnia 6.00 → 6.25 m na 12.5 m | jezdnia 6.50 → 6.25 m na 12.5 m | 0.25 | PRZEJŚCIE | derived:seam_taper — przekroje nominalne różnią się (największy skok krawędzi 0.250 m); krzywa S 25.0 m, połowa w każdym kaflu |

## Drogi trasy — wszystkie parametry

| para | droga / id | parametr | lewa | prawa | Δ | wynik | źródło |
|---|---|---|---|---|---|---|---|
| bialystok-skorupy / bialystok-mickiewicza | w279872872 trunk (trasa) | szerokość jezdni [m] | 8.5 | 8.5 | 0 | OK | derived:network |
| bialystok-skorupy / bialystok-mickiewicza | w279872872 trunk (trasa) | pasy × szer. pasa [m] | 2 × 3.75 | 2 × 3.75 | — | OK | derived:network |
| bialystok-skorupy / bialystok-mickiewicza | w279872872 trunk (trasa) | opaska (edge_strip) [m] | 0.5 | 0.5 | 0 | OK | derived:network |
| bialystok-skorupy / bialystok-mickiewicza | w279872872 trunk (trasa) | rozstaw linii krawędziowych [m] | 7.74 | 7.74 | 0 | OK | derived:network |
| bialystok-skorupy / bialystok-mickiewicza | w279872872 trunk (trasa) | szer. linii krawędziowej [m] | 0.24 | 0.24 | 0 | OK | derived:network |
| bialystok-skorupy / bialystok-mickiewicza | w279872872 trunk (trasa) | linia krawędziowa L | ciągła | ciągła | — | OK | derived:network |
| bialystok-skorupy / bialystok-mickiewicza | w279872872 trunk (trasa) | linia krawędziowa P | ciągła | ciągła | — | OK | derived:network |
| bialystok-skorupy / bialystok-mickiewicza | w279872872 trunk (trasa) | linia środkowa | brak | brak | — | OK | derived:network |
| bialystok-skorupy / bialystok-mickiewicza | w279872872 trunk (trasa) | krawędź asfaltu P [m od osi] | 4.25 | 4.25 | 0 | OK | derived:network (hw + pobocze utwardzone) |
| bialystok-skorupy / bialystok-mickiewicza | w279872872 trunk (trasa) | pobocze P | krawężnik | krawężnik | — | OK | derived:network (assign_sides, 2. przebieg) |
| bialystok-skorupy / bialystok-mickiewicza | w279872872 trunk (trasa) | krawędź asfaltu L [m od osi] | 4.25 | 4.25 | 0 | OK | derived:network (hw + pobocze utwardzone) |
| bialystok-skorupy / bialystok-mickiewicza | w279872872 trunk (trasa) | pobocze L | krawężnik | krawężnik | — | OK | derived:network (assign_sides, 2. przebieg) |
| bialystok-skorupy / bialystok-mickiewicza | w279872872 trunk (trasa) | oświetlenie | reguła klasy | reguła klasy | — | OK | derived:network |
| bialystok-skorupy / bialystok-mickiewicza | w279872872 trunk (trasa) | wys. terenu w osi Z [m] | 142.29 | 142.29 | 0 | OK | graph:z_terrain (NMT wave-offline-nmt-bialystok-skorupy) / graph:z_terrain (NMT gugik-nmt-2025-bialystok-mickiewicza) |
| bialystok-skorupy / bialystok-mickiewicza | w279872872 trunk (trasa) | szer. jezdni ostatni build [m] | 8.5 | 8.5 | 0 | OK | generated:roads_qa |
| bialystok-skorupy / bialystok-mickiewicza | w279872872 trunk (trasa) | położenie osi na szwie [m] | (781067.09, 592328.60) | (781067.09, 592328.60) | 0 | OK | derived:network |
