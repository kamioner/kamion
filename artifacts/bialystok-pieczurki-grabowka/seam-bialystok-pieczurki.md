## Szwy — podsumowanie

| para | szew | dróg | na trasie | FAIL | UWAGA | PRZEJŚCIE |
|---|---|---|---|---|---|---|
| bialystok-pieczurki-grabowka / bialystok-pieczurki | x = 783115 | 5 | 1 | 0 | 0 | 2 |

## FAIL / UWAGA / PRZEJŚCIE

| para | droga / id | parametr | lewa | prawa | Δ | wynik | źródło |
|---|---|---|---|---|---|---|---|
| bialystok-pieczurki-grabowka / bialystok-pieczurki | w614216220 tertiary (trasa) | przejście szerokości (ADR 0275) | jezdnia 6.50 → 6.25 m na 25.0 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | jezdnia 6.00 → 6.25 m na 25.0 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | 0.5 | PRZEJŚCIE | derived:seam_taper — przekroje nominalne różnią się (największy skok krawędzi 0.500 m); krzywa S 50.0 m, połowa w każdym kaflu |
| bialystok-pieczurki-grabowka / bialystok-pieczurki | w1453402568 tertiary | przejście szerokości (ADR 0275) | jezdnia 7.00 → 7.00 m na 10.0 m; oś do środka między osiami nominalnymi (odsunięcie 0.051 m, np. D94) | jezdnia 7.00 → 7.00 m na 10.0 m; oś do środka między osiami nominalnymi (odsunięcie 0.051 m, np. D94) | 0.051 | PRZEJŚCIE | derived:seam_taper — przekroje nominalne różnią się (największy skok krawędzi 0.051 m); krzywa S 20.0 m, połowa w każdym kaflu |

## Drogi trasy — wszystkie parametry

| para | droga / id | parametr | lewa | prawa | Δ | wynik | źródło |
|---|---|---|---|---|---|---|---|
| bialystok-pieczurki-grabowka / bialystok-pieczurki | w614216220 tertiary (trasa) | szerokość jezdni [m] | 6.25 | 6.25 | 0 | OK | derived:network |
| bialystok-pieczurki-grabowka / bialystok-pieczurki | w614216220 tertiary (trasa) | pasy × szer. pasa [m] | 2 × 3.12 | 2 × 3.12 | — | OK | derived:network (lanes_follow_width: lokalnie, sekcja 3.25) / derived:network (lanes_follow_width: lokalnie, sekcja 3.00) |
| bialystok-pieczurki-grabowka / bialystok-pieczurki | w614216220 tertiary (trasa) | opaska (edge_strip) [m] | 0 | 0 | 0 | OK | derived:network |
| bialystok-pieczurki-grabowka / bialystok-pieczurki | w614216220 tertiary (trasa) | rozstaw linii krawędziowych [m] | — | — | — | OK | derived:network |
| bialystok-pieczurki-grabowka / bialystok-pieczurki | w614216220 tertiary (trasa) | szer. linii krawędziowej [m] | — | — | — | OK | derived:network |
| bialystok-pieczurki-grabowka / bialystok-pieczurki | w614216220 tertiary (trasa) | linia krawędziowa L | brak | brak | — | OK | derived:network |
| bialystok-pieczurki-grabowka / bialystok-pieczurki | w614216220 tertiary (trasa) | linia krawędziowa P | brak | brak | — | OK | derived:network |
| bialystok-pieczurki-grabowka / bialystok-pieczurki | w614216220 tertiary (trasa) | linia środkowa | P-1b przerywana (2/4) | P-1b przerywana (2/4) | — | OK | derived:network |
| bialystok-pieczurki-grabowka / bialystok-pieczurki | w614216220 tertiary (trasa) | krawędź asfaltu P [m od osi] | 3.125 | 3.125 | 0 | OK | derived:network (hw + pobocze utwardzone) |
| bialystok-pieczurki-grabowka / bialystok-pieczurki | w614216220 tertiary (trasa) | pobocze P | krawężnik | krawężnik | — | OK | derived:network (assign_sides, 2. przebieg) |
| bialystok-pieczurki-grabowka / bialystok-pieczurki | w614216220 tertiary (trasa) | krawędź asfaltu L [m od osi] | 3.125 | 3.125 | 0 | OK | derived:network (hw + pobocze utwardzone) |
| bialystok-pieczurki-grabowka / bialystok-pieczurki | w614216220 tertiary (trasa) | pobocze L | krawężnik | krawężnik | — | OK | derived:network (assign_sides, 2. przebieg) |
| bialystok-pieczurki-grabowka / bialystok-pieczurki | w614216220 tertiary (trasa) | oświetlenie | reguła klasy | reguła klasy | — | OK | derived:network |
| bialystok-pieczurki-grabowka / bialystok-pieczurki | w614216220 tertiary (trasa) | wys. terenu w osi Z [m] | 163.94 | 163.94 | 0 | OK | graph:z_terrain (NMT wave-offline-nmt-bialystok-pieczurki-grabowka) / graph:z_terrain (NMT wave-offline-nmt-bialystok-pieczurki) |
| bialystok-pieczurki-grabowka / bialystok-pieczurki | w614216220 tertiary (trasa) | szer. jezdni ostatni build [m] | 6.5 | — | — | N/D | generated:roads_qa / brak łańcucha w roads_qa |
| bialystok-pieczurki-grabowka / bialystok-pieczurki | w614216220 tertiary (trasa) | przejście szerokości (ADR 0275) | jezdnia 6.50 → 6.25 m na 25.0 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | jezdnia 6.00 → 6.25 m na 25.0 m; oś do środka między osiami nominalnymi (odsunięcie 0.250 m, np. D94) | 0.5 | PRZEJŚCIE | derived:seam_taper — przekroje nominalne różnią się (największy skok krawędzi 0.500 m); krzywa S 50.0 m, połowa w każdym kaflu |
| bialystok-pieczurki-grabowka / bialystok-pieczurki | w614216220 tertiary (trasa) | położenie osi na szwie [m] | (783114.93, 593655.39) | (783114.93, 593655.39) | 0 | OK | derived:network |
