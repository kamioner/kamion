# Zabłudowska — DO POPRAWY

Import Win64 i VQA ukończone. Wstrzymać odbiór do czasu sprawdzenia przejazdu przez szwy i poprawy otoczenia drogi.

## Pomiary

- Stan wejściowy i po kontroli bez zmian w regionie. 238 węzłów, 241 krawędzi i 759 budynków. Manifest wymienia 64 GLB, na wejściu dostępne 0. Prywatna mapa wysokości odtworzona z ASC, 0 → 1 plik 2049², SHA256 zgodny z terrain.json.
- Budżety 76 zaliczonych, 1 błąd test_base_m_is_the_measured_median. Globalne odchylenie 0,12 m przy wymaganiu < 0,10 m. Do właściciela typologii.
- test_bialystok_full i test_route_links_s23 łącznie 18 zaliczonych i 2 błędy. DW678-01 → DW669-wiadukt ma różnicę 0,213 m przy limicie 0,1 m. DW678-06-to-krywlany ma 5 próbek poza nawierzchnią. Oba poza badanym kaflem.
- Dowody w katalogu raportu na dysku lidera — budget.txt, gis.txt, check.txt i slot.log. Skrypty check.py i nmt.py uruchamiać przez wgpy.cmd z katalogu worktree.

## Szwy i zadania dla codex-bialystok-integ2-s25

W route_links.yaml brak połączeń kafla. CSV zawiera dwóch kandydatów UNVERIFIED. N ze Stocznią zgodne 4/4 punkty graniczne XY, maks. różnica Z terenu 0 m, oś Zabłudowskiej 154,32 m po obu stronach. W ma 5 punktów, brak roads.graph.json Dojlid Górnych. E to koniec trasy, brak kandydata w CSV. Przed aktywacją w katalogu i menu uzupełnić graf zachodni, wskazać kontynuację E, sprawdzić nawierzchnie i dodać przejezdne linki z próbą w obu kierunkach. Zweryfikować podparcie czterech próbek E→N na dołączonych kaflach. Przejazd w playerze UNVERIFIED.

## Referencje

67/67 plików zgodnych SHA256. Najbliższe pozycje według EPSG:2180. Azymuty z manifestu są orientacyjne. Oryginały Mapillary na [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/).

| Kamera | Źródło i autor | Odległość | Kierunek kamera / foto | Kontrola |
|---|---|---:|---|---|
| approach_se | [F24 strudel](https://www.mapillary.com/app/?pKey=1354476342179049) | 20,2 m | 131,8° / 135° | poręcze i bariery |
| e_seam | [F54 d3mol3k](https://www.mapillary.com/app/?pKey=1185820192770986) | 11,3 m | 142,7° / 141° | wiata po lewej, chodnik po prawej |
| n_seam | [F01 strudel](https://www.mapillary.com/app/?pKey=1582923975594477) | 2,7 m | 311,4° / 134° | przeciwny kierunek, zebra i latarnie |
| approach_nw | [F42 d3mol3k](https://www.mapillary.com/app/?pKey=399755346155225) | 6,1 m | 311,7° / 144° | przeciwny kierunek, hala i granica miejscowości |


## Budowa i kontrola przejazdu

Prywatna kopia w artifacts/odbior-bialystok-dojlidy-zabludowska-s25/stage w worktree, z zapisanym kontekstem OSM i ograniczeniami. Pierwszą próbę przerwał brak PRG w kopii. Po uzupełnieniu build_world ukończony w 953 s. Eksport 818 punktów, 1634 m. Import Win64 po skróceniu ścieżki projektu tymczasowym aliasem dysku, 64 sektory, 25 w korytarzu. Low 90,9 MB, High 209,9 MB według WORLD_MEMORY. GLB High 0 → 64, Low 0 → 64. Audyt potwierdził 192 produkty i 48 370 instancji. Logi build2.log, export.log, import.log.

- N→E 0/818 próbek bez nawierzchni. E→N 4/818 bez nawierzchni, dokładnie te same cztery poza granicą co w ADR. Indeksy 0 i 1 wychodzą na wschód o 1,594 i 0,386 m, 816 i 817 na północ o 1,303 i 2,626 m. Wewnątrz pola brak luk w próbkach. Zero wykrytych kolizji w obu kierunkach. To kontrola siatki, przejazd z sąsiadami pozostaje zablokowany bez linków i scen. Patrz [audyt](world-audit.json) i [granice](boundaries.txt).
- [Analiza pasów](road_consistency_qa.json) wykryła 8 lane_blind_end, w tym 4 na trasie przy 2076000613, 1900443006 (dwa) i 2704950455. Sprawdzić ciągłość pasów po integracji. Nie przycinać końców trasy bez próby na sąsiednich kaflach.

## VQA High Win64

Od lewej zdjęcie, clear i overcast. 4/4 kamery w każdej pogodzie, MSAA 4, skala 1. Pełne PNG w clear i overcast w katalogu dowodów. Jedna seria bazowa. Nie zmieniano regionu ani ustawień głównego projektu, więc nie ma osobnej serii po poprawkach.

![F24 i oba widoki mostu](F24.png)

F24 — są obustronne bariery. Nie widać drugiego rzędu poręczy. Zieleń przy drodze jest rzadsza niż na zdjęciu. Sprawdzić z pozycji zdjęcia przed korektą ze względu na przesunięcie 20,2 m.

![F54 i szew wschodni](F54.png)

F54 — przy szwie wschodnim w obu pogodach zamiast chodnika po prawej widać trawę. Nie widać wiaty po lewej. Sprawdzić lokalizację przystanku i ciąg chodnika, następnie uzupełnić authored_overrides.

![F01 i szew północny](F01.png)

F01 — kamera patrzy na północny szew. Znak zakazu na środku zasłania drogę, oznakowanie poziome urywa się. Sprawdzić ponownie po podłączeniu Stoczni. Zdjęcie w przeciwnym kierunku nie rozstrzyga obecności zebry.

![F42 i widok na północny zachód](F42.png)

F42 — w grze widoczny znak końca obszaru zabudowanego. Zdjęcie pokazuje granicę miejscowości z przeciwnej strony. Do porównania tablic potrzebny kadr ku SE.

Zmiany na gałęzi wyłącznie w katalogu dowodów — STATUS.md, WYNIKI.md, check.py, nmt.py, zdjęcia refs, zestawienia PNG i wyniki audytu. Bez zmian menu, katalogu i route_links.
