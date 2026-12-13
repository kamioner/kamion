## Szwy — podsumowanie

| para | szew | dróg | na trasie | FAIL | UWAGA | PRZEJŚCIE |
|---|---|---|---|---|---|---|
| bialystok-pieczurki / bialystok-bojary | x = 781067 | 10 | 1 | 1 | 0 | 1 |

## FAIL / UWAGA / PRZEJŚCIE

| para | droga / id | parametr | lewa | prawa | Δ | wynik | źródło |
|---|---|---|---|---|---|---|---|
| bialystok-pieczurki / bialystok-bojary | w223704943 trunk | pobocze P | krawężnik (płasko) | krawężnik | — | FAIL | derived:network (assign_sides, 2. przebieg) |
| bialystok-pieczurki / bialystok-bojary | w606396451 trunk_link | przejście szerokości (ADR 0275) | jezdnia 5.75 → 5.75 m na 10.0 m | jezdnia 5.75 → 5.75 m na 10.0 m | 0.001 | PRZEJŚCIE | derived:seam_taper — przekroje nominalne różnią się (największy skok krawędzi 0.001 m); krzywa S 20.0 m, połowa w każdym kaflu |

## Drogi trasy — wszystkie parametry

| para | droga / id | parametr | lewa | prawa | Δ | wynik | źródło |
|---|---|---|---|---|---|---|---|
| bialystok-pieczurki / bialystok-bojary | w183259035 tertiary (trasa) | szerokość jezdni [m] | 6.5 | 6.5 | 0 | OK | derived:network |
| bialystok-pieczurki / bialystok-bojary | w183259035 tertiary (trasa) | pasy × szer. pasa [m] | 2 × 3.25 | 2 × 3.25 | — | OK | derived:network |
| bialystok-pieczurki / bialystok-bojary | w183259035 tertiary (trasa) | opaska (edge_strip) [m] | 0 | 0 | 0 | OK | derived:network |
| bialystok-pieczurki / bialystok-bojary | w183259035 tertiary (trasa) | rozstaw linii krawędziowych [m] | — | — | — | OK | derived:network |
| bialystok-pieczurki / bialystok-bojary | w183259035 tertiary (trasa) | szer. linii krawędziowej [m] | — | — | — | OK | derived:network |
| bialystok-pieczurki / bialystok-bojary | w183259035 tertiary (trasa) | linia krawędziowa L | brak | brak | — | OK | derived:network |
| bialystok-pieczurki / bialystok-bojary | w183259035 tertiary (trasa) | linia krawędziowa P | brak | brak | — | OK | derived:network |
| bialystok-pieczurki / bialystok-bojary | w183259035 tertiary (trasa) | linia środkowa | P-1b przerywana (2/4) | P-1b przerywana (2/4) | — | OK | derived:network |
| bialystok-pieczurki / bialystok-bojary | w183259035 tertiary (trasa) | krawędź asfaltu P [m od osi] | 3.25 | 3.25 | 0 | OK | derived:network (hw + pobocze utwardzone) |
| bialystok-pieczurki / bialystok-bojary | w183259035 tertiary (trasa) | pobocze P | krawężnik | krawężnik | — | OK | derived:network (assign_sides, 2. przebieg) |
| bialystok-pieczurki / bialystok-bojary | w183259035 tertiary (trasa) | krawędź asfaltu L [m od osi] | 3.25 | 3.25 | 0 | OK | derived:network (hw + pobocze utwardzone) |
| bialystok-pieczurki / bialystok-bojary | w183259035 tertiary (trasa) | pobocze L | krawężnik | krawężnik | — | OK | derived:network (assign_sides, 2. przebieg) |
| bialystok-pieczurki / bialystok-bojary | w183259035 tertiary (trasa) | oświetlenie | reguła klasy | reguła klasy | — | OK | derived:network |
| bialystok-pieczurki / bialystok-bojary | w183259035 tertiary (trasa) | wys. terenu w osi Z [m] | 143.11 | — | — | N/D | graph:z_terrain (NMT wave-offline-nmt-bialystok-pieczurki) / brak (z_terrain = null na krawędzi S/E kafla; NMT gugik-nmt-2025-bialystok-bojary) — Y drogi nie ma w generated/*.json (chunki glb w Data/raw); z_terrain tylko po jednej stronie. Różne roczniki NMT (? / 2025): możliwy skok terenu ≤ 0,5 m (ADR 0214) |
| bialystok-pieczurki / bialystok-bojary | w183259035 tertiary (trasa) | szer. jezdni ostatni build [m] | 6.5 | 6.5 | 0 | OK | generated:roads_qa |
| bialystok-pieczurki / bialystok-bojary | w183259035 tertiary (trasa) | położenie osi na szwie [m] | (781067.00, 594737.18) | (781067.00, 594737.18) | 0 | OK | derived:network |
