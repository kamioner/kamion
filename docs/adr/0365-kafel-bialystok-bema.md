# 0365 — Białystok Bema, pole (−1, −2)

Decyzja do odbioru offline. Zachowujemy prostokąt 2048 m i przypięty NMT 2025 z planu wejść. Trasa W–E prowadzi od w234926679 Hetmańską przez tunel Fieldorfa do w249649182 Kopernika. Pogodna stanowi osobną odnogę. Od zachodniego startu do końca w55805648 graf jednokierunkowy daje 2932 m. Trzy relacje zakazu zawracania na tej odnodze mają inne waye docelowe niż kolejne odcinki ścieżki. Graf nie dowodzi legalności. Brak potwierdzenia skrajni tunelu i znaków dla zestawu. Reguła facade_rules włącza zużycie dachów zgodnie z test_urban_facades_p2_s25.

## Odbiór placów

Porównano podlaskie-261108.osm.pbf, graf, ortofoto GUGiK i rzut GLB w artifacts/bialystok-bema/junctions. Wszystkie trzy obszary mają landuse=industrial. Odległość oznacza minimum od punktu z karty do osi service. R to najmniejszy promień okręgu przez trzy kolejne punkty tej krawędzi. Promień skrętu przy bramie, obwiednia naczepy i aktualne ograniczenia terenowe pozostają UNVERIFIED.

| Obszar | Oś | Odległość / R [m] | Wniosek |
|---|---|---|---|
| 228404366 | 220322802 | 82,41 / 17,45 | Hale i plac na orto, brak ciągłej nawierzchni w rzucie do punktu. Pierwszy do kontroli bramy. |
| 1192582191 | 210298223 | 1,34 / 12,40 | Droga przy torach ma access=no w PBF. Wykluczona mimo połączenia grafu. |
| 1167321217 | 760754660 | 89,87 / 192,79 | Przy torach widać dojazd i zabudowę, rzut nie potwierdza pełnej pętli manewrowej. |

Nie aktywować zlecenia. Potrzebne aktualne potwierdzenie dostępu i przejazd zestawu. Ograniczenia wygenerowano z 27 relacji, 6 nieodwzorowanych w KRTG. Pomiary w audit.py i audit.txt. Bez ręcznych zmian grafu i bez publikacji szwów przed odbiorem.
