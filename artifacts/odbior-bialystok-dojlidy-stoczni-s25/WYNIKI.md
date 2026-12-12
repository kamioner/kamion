# Dojlidy–Stoczni · DO POPRAWY

Gałąź odbior-bialystok-dojlidy-stoczni-s25, ADR 0371. Brakuje przejazdu przez dwa aktywne szwy i detali organizacji ruchu. Globalna bramka typologii jest czerwona.

## Pomiary

- [GIS](tests.log) przed zmianą kamer, 81 PASS i 1 FAIL w sześciu plikach (cztery budżetowe, test_bialystok_full i test_region_generic_0166). test_typology_0238.py:524 wymaga odchylenia poniżej 0,1 m od 1,50 m. Mediana 1,38 m dla 57 640 obiektów, [bez Stoczni](check.log) również 1,38 m dla 57 165. Lider powinien ocenić kalibrację BASE_M na pełnym zbiorze.
- Prywatna kopia run pod katalogiem dowodów worktree, 15 zgodnych SHA. [build_region](region.log) bez różnic. [build_world](world.log) --context --refresh-restrictions 970,5 s. [Eksport](route.log) 565 punktów, 1129 m. Odłączona Stawowa, 8 lane_blind_end poza trasą, jedna ściana terenu 0,296 m.
- [Import Win64](import.log) i [ponowny import](after.log) Low+High, materiały High, CityBudget B. 64 → 64 chunki, High 207,8 → 207,8 MB, Low 94,6 → 94,6 MB. Pominięta opcjonalna warstwa asphalt_detail_photo z powodu braku zdjęcia. Kopia import-region użyła wgpy.cmd do skryptów Python.
- Zmiana wyłącznie kamer w Data/Regions/bialystok-dojlidy-stoczni/control_cameras_place.authored.json przez refs.py, STATUS.md i dowodów. Po zmianie użyto -ControlCameras matched.json. Bez zmian geometrii. High 54 → 57 PNG na pogodę, w tym 12 → 15 perspektyw terenowych. ortho_tile nie występuje w wynikach perspektywicznych Unity.
- [Przed clear](clear.jpg) · [przed overcast](overcast.jpg) · [po clear](after-clear.jpg) · [po overcast](after-overcast.jpg)

![High po dodaniu kamer](after-clear.jpg)

## Porównanie z research/refs-bialystok-dojlidy-stoczni

Pary lokalne w C:/Users/matma/Documents/Claude/kamion/artifacts/odbior-bialystok-dojlidy-stoczni-s25/ obok pełnych PNG. Zdjęcia tylko do oglądania, poza Git. Po lewej pomniejszona referencja Mapillary [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/), po prawej render. Pozycja i azymut z manifest.csv, wysokość oka i FOV WORKING_VALUE. Różnice perspektywy ograniczają porównanie.

- M03-clear.jpg i M03-overcast.jpg, [richlv](https://www.mapillary.com/app/?pKey=113964220745461). Wiata po prawej zgodna. Brak widocznej zapowiedzi ograniczenia HGV i kreskowania. Wstrzymać skręt w Stoczni do weryfikacji wyjątku.
- M13-clear.jpg i M13-overcast.jpg, [zsolt](https://www.mapillary.com/app/?pKey=814603346096413). Czerwona wiata po lewej zgodna. Sprawdzić oznakowanie lewoskrętu, odtworzyć szpaler drzew przy Zagórkach.
- M25-clear.jpg i M25-overcast.jpg, [d3mol3k](https://www.mapillary.com/app/?pKey=1155854678767573). Nie widać azylu, żółtej bariery i czerwonego przejazdu. Sprawdzić położenie względem osi przed korektą.

## Szwy i zadanie dla codex-bialystok-integ2-s25

| Szew | Drogi / na trasie | FAIL / UWAGA | Szerokość DK19 | Odstęp końców eksportu |
|---|---|---|---|---|
| [Kolonia E → Stoczni W](kolonia.md) | 8 / 1 | 0 / 0 | 9 / 9 m | 0,141 m |
| [Stoczni S → Zabłudowska N](zabludowska.md) | 4 / 1 | 0 / 0 | 11,5 / 11,5 m | 0 m |

Na W dwa przejścia przekroju, w tym przesunięcie osi DK19 o 0,25 m. [Kontrola obwiedni](obstacles.json) 1128,6 m, zero kolizji i przeszkód wizualnych. [Trzy próbki bez nawierzchni](trace.log) poza ±1024 m. Pomiar sąsiadów z grafów, roads_qa i eksportów tras, bez dwustronnego testu GLB.

**Przejazd w grze UNVERIFIED.** Obie pary tylko w route_links.bialystok-candidates.csv jako UNVERIFIED, brak wpisów w route_links.yaml i lokalnych światów sąsiadów. W edge-west widać zaporę w pojedynczej scenie. Integrator powinien włączyć trzy kafle w zestawie testowym, sprawdzić katalog i wybór trasy w menu, dodać oba połączenia, potwierdzić usuwanie zapór po załadowaniu sąsiadów i przejechać zestawem DK19 W → S. Nie zmieniano plików wspólnych ani chronionych katalogów.
