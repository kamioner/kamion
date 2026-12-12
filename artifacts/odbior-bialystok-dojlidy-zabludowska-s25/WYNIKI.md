# Zabłudowska — DO POPRAWY

Odbiór offline. Nie dopuszczać do wydania na podstawie samego grafu.

## Pomiary

- Stan wejściowy i po kontroli bez zmian w regionie. 238 węzłów, 241 krawędzi i 759 budynków. Manifest wymienia 64 GLB, na wejściu dostępne 0. Prywatna mapa wysokości odtworzona z ASC, 0 → 1 plik 2049², SHA256 zgodny z terrain.json.
- Budżety 76 zaliczonych, 1 błąd test_base_m_is_the_measured_median. Globalne odchylenie 0,12 m przy wymaganiu < 0,10 m. Do właściciela typologii.
- test_bialystok_full i test_route_links_s23 łącznie 18 zaliczonych i 2 błędy. DW678-01 → DW669-wiadukt ma różnicę 0,213 m przy limicie 0,1 m. DW678-06-to-krywlany ma 5 próbek poza nawierzchnią. Oba poza badanym kaflem.
- Dowody w katalogu raportu na dysku lidera — budget.txt, gis.txt, check.txt i slot.log. Skrypty check.py i nmt.py uruchamiać przez wgpy.cmd z katalogu worktree.

## Szwy i zadania dla codex-bialystok-integ2-s25

W route_links.yaml brak połączeń kafla. CSV zawiera dwóch kandydatów UNVERIFIED. N ze Stocznią zgodne 4/4 punkty graniczne XY, maks. różnica Z terenu 0 m, oś Zabłudowskiej 154,32 m po obu stronach. W ma 5 punktów, brak roads.graph.json Dojlid Górnych. E to koniec trasy, brak kandydata w CSV. Przed aktywacją w katalogu i menu uzupełnić graf zachodni, wskazać kontynuację E, sprawdzić nawierzchnie i dodać przejezdne linki z próbą w obu kierunkach. Ponownie zmierzyć 4 próbki E→N poza bbox z ADR 0372. Przejazd w playerze UNVERIFIED.

## Referencje

67/67 plików zgodnych SHA256. Najbliższe pozycje według EPSG:2180. Azymuty z manifestu są orientacyjne. Oryginały Mapillary na [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/).

| Kamera | Źródło i autor | Odległość | Kierunek kamera / foto | Kontrola |
|---|---|---:|---|---|
| approach_se | [F24 strudel](https://www.mapillary.com/app/?pKey=1354476342179049) | 20,2 m | 131,8° / 135° | poręcze i bariery |
| e_seam | [F54 d3mol3k](https://www.mapillary.com/app/?pKey=1185820192770986) | 11,3 m | 142,7° / 141° | wiata po lewej, chodnik po prawej |
| n_seam | [F01 strudel](https://www.mapillary.com/app/?pKey=1582923975594477) | 2,7 m | 311,4° / 134° | przeciwny kierunek, zebra i latarnie |
| approach_nw | [F42 d3mol3k](https://www.mapillary.com/app/?pKey=399755346155225) | 6,1 m | 311,7° / 144° | przeciwny kierunek, hala i granica miejscowości |

![F24](refs/F24.jpg)
![F54](refs/F54.jpg)
![F01](refs/F01.jpg)
![F42](refs/F42.jpg)
