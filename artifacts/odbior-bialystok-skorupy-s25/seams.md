## Szwy — podsumowanie

| para | szew | dróg | na trasie | FAIL | UWAGA | PRZEJŚCIE |
|---|---|---|---|---|---|---|
| bialystok-skorupy / bialystok-pieczurki | y = 593151 | 7 | 1 | 0 | 0 | 3 |
| bialystok-skorupy / bialystok-mickiewicza | x = 781067 | 18 | 1 | 0 | 0 | 2 |
| bialystok-skorupy / bialystok-dojlidy-kolonia | y = 591103 | 6 | 0 | 0 | 0 | 1 |

## FAIL / UWAGA / PRZEJŚCIE

| para | droga / id | parametr | lewa | prawa | Δ | wynik | źródło |
|---|---|---|---|---|---|---|---|
| bialystok-skorupy / bialystok-pieczurki | w263729776 trunk | przejście szerokości (ADR 0275) | jezdnia 12.25 → 12.25 m na 4.4 m; oś do środka między osiami nominalnymi (odsunięcie 0.375 m, np. D94) | jezdnia 12.25 → 12.25 m na 4.4 m; oś do środka między osiami nominalnymi (odsunięcie 0.375 m, np. D94) | 0.375 | PRZEJŚCIE | derived:seam_taper — przekroje nominalne różnią się (największy skok krawędzi 0.375 m); krzywa S 8.8 m, połowa w każdym kaflu |
| bialystok-skorupy / bialystok-pieczurki | w263787044 primary (trasa) | przejście szerokości (ADR 0275) | jezdnia 14.00 → 14.00 m na 25.0 m; oś do środka między osiami nominalnymi (odsunięcie 0.500 m, np. D94) | jezdnia 14.00 → 14.00 m na 25.0 m; oś do środka między osiami nominalnymi (odsunięcie 0.500 m, np. D94) | 0.5 | PRZEJŚCIE | derived:seam_taper — przekroje nominalne różnią się (największy skok krawędzi 0.500 m); krzywa S 50.0 m, połowa w każdym kaflu |
| bialystok-skorupy / bialystok-pieczurki | w1120729062 trunk | przejście szerokości (ADR 0275) | jezdnia 12.25 → 12.25 m na 18.8 m; oś do środka między osiami nominalnymi (odsunięcie 0.374 m, np. D94) | jezdnia 12.25 → 12.25 m na 18.8 m; oś do środka między osiami nominalnymi (odsunięcie 0.374 m, np. D94) | 0.375 | PRZEJŚCIE | derived:seam_taper — przekroje nominalne różnią się (największy skok krawędzi 0.375 m); krzywa S 37.5 m, połowa w każdym kaflu |
| bialystok-skorupy / bialystok-mickiewicza | w180542546 residential | szer. jezdni ostatni build [m] | 6 | 6.5 | 0.5 | PRZEJŚCIE | generated:roads_qa — szerokości sekcji (nominalne) — różnicę niesie przejście ADR 0275 |
| bialystok-skorupy / bialystok-mickiewicza | w180542546 residential | przejście szerokości (ADR 0275) | jezdnia 6.00 → 6.25 m na 12.5 m | jezdnia 6.50 → 6.25 m na 12.5 m | 0.25 | PRZEJŚCIE | derived:seam_taper — przekroje nominalne różnią się (największy skok krawędzi 0.250 m); krzywa S 25.0 m, połowa w każdym kaflu |
| bialystok-skorupy / bialystok-dojlidy-kolonia | w484612099 service | przejście szerokości (ADR 0275) | jezdnia 5.50 → 5.50 m na 12.5 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | jezdnia 5.50 → 5.50 m na 12.5 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | 0.25 | PRZEJŚCIE | derived:seam_taper — przekroje nominalne różnią się (największy skok krawędzi 0.250 m); krzywa S 25.0 m, połowa w każdym kaflu |

## Drogi trasy — wszystkie parametry

| para | droga / id | parametr | lewa | prawa | Δ | wynik | źródło |
|---|---|---|---|---|---|---|---|
| bialystok-skorupy / bialystok-pieczurki | w263787044 primary (trasa) | szerokość jezdni [m] | 14 | 14 | 0 | OK | derived:network |
| bialystok-skorupy / bialystok-pieczurki | w263787044 primary (trasa) | pasy × szer. pasa [m] | 4 × 3.38 | 4 × 3.38 | — | OK | derived:network |
| bialystok-skorupy / bialystok-pieczurki | w263787044 primary (trasa) | opaska (edge_strip) [m] | 0.25 | 0.25 | 0 | OK | derived:network |
| bialystok-skorupy / bialystok-pieczurki | w263787044 primary (trasa) | rozstaw linii krawędziowych [m] | — | — | — | OK | derived:network |
| bialystok-skorupy / bialystok-pieczurki | w263787044 primary (trasa) | szer. linii krawędziowej [m] | — | — | — | OK | derived:network |
| bialystok-skorupy / bialystok-pieczurki | w263787044 primary (trasa) | linia krawędziowa L | brak | brak | — | OK | derived:network |
| bialystok-skorupy / bialystok-pieczurki | w263787044 primary (trasa) | linia krawędziowa P | brak | brak | — | OK | derived:network |
| bialystok-skorupy / bialystok-pieczurki | w263787044 primary (trasa) | linia środkowa | brak | brak | — | OK | derived:network |
| bialystok-skorupy / bialystok-pieczurki | w263787044 primary (trasa) | krawędź asfaltu P [m od osi] | 7 | 7 | 0 | OK | derived:network (hw + pobocze utwardzone) |
| bialystok-skorupy / bialystok-pieczurki | w263787044 primary (trasa) | pobocze P | krawężnik | krawężnik | — | OK | derived:network (assign_sides, 2. przebieg) |
| bialystok-skorupy / bialystok-pieczurki | w263787044 primary (trasa) | krawędź asfaltu L [m od osi] | 7 | 7 | 0 | OK | derived:network (hw + pobocze utwardzone) |
| bialystok-skorupy / bialystok-pieczurki | w263787044 primary (trasa) | pobocze L | krawężnik | krawężnik | — | OK | derived:network (assign_sides, 2. przebieg) |
| bialystok-skorupy / bialystok-pieczurki | w263787044 primary (trasa) | oświetlenie | reguła klasy | reguła klasy | — | OK | derived:network |
| bialystok-skorupy / bialystok-pieczurki | w263787044 primary (trasa) | wys. terenu w osi Z [m] | 151.58 | 151.58 | 0 | OK | graph:z_terrain (NMT wave-offline-nmt-bialystok-skorupy) / graph:z_terrain (NMT wave-offline-nmt-bialystok-pieczurki) |
| bialystok-skorupy / bialystok-pieczurki | w263787044 primary (trasa) | szer. jezdni ostatni build [m] | 14 | — | — | N/D | generated:roads_qa / brak łańcucha w roads_qa |
| bialystok-skorupy / bialystok-pieczurki | w263787044 primary (trasa) | przejście szerokości (ADR 0275) | jezdnia 14.00 → 14.00 m na 25.0 m; oś do środka między osiami nominalnymi (odsunięcie 0.500 m, np. D94) | jezdnia 14.00 → 14.00 m na 25.0 m; oś do środka między osiami nominalnymi (odsunięcie 0.500 m, np. D94) | 0.5 | PRZEJŚCIE | derived:seam_taper — przekroje nominalne różnią się (największy skok krawędzi 0.500 m); krzywa S 50.0 m, połowa w każdym kaflu |
| bialystok-skorupy / bialystok-pieczurki | w263787044 primary (trasa) | położenie osi na szwie [m] | (782459.99, 593151.08) | (782459.99, 593151.08) | 0 | OK | derived:network |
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
