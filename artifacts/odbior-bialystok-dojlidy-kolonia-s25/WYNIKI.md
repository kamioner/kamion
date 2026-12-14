# Dojlidy-Kolonia • DO POPRAWY

13.12.2026 • ADR 0362 • odbiór po scaleniu d4263809a

**Blokada przejazdu.** Wszystkie cztery relacje są tylko w route_links.bialystok-candidates.csv jako UNVERIFIED. Brak wpisów w aktywnym YAML i JSON. Przejazd zestawu, ciągłość wysokości i kolizji oraz zamknięcia pozostają UNVERIFIED. Nie wykonano testu w playerze. [Porównanie końców grafów](seams-new.txt) po identyfikatorze drogi i dokładnych współrzędnych daje przed i po scaleniu W 9/9 (oba kierunki Kuronia), E 8/8, N 6/6. S ma 7 końców bez grafu Dojlid Górnych.

## Wyniki

- Wznowiono z prywatnego eksportu WIP. NMT zgodny z SHA regionu. build_world wyeksportował 64 GLB High (656 MiB) i 64 Low (305 MiB). Po zatrzymaniu zapisu manifestu wznowiono far_field osobno, dwa dodatkowe GLB. KRTG 405 węzłów, 452 krawędzie, 3 z 5 relacji OSM bez mapowania. Nie powtarzano pełnego build_world po scaleniu.
- [Trasa repo → eksport](route.txt) 2775,84 → 2776,15 m, 1388 → 1389 próbek. Bez zmiany kolejności 29 krawędzi i 30 węzłów. Różnicy próbkowania nie przeniesiono do danych źródłowych.
- [Import Win64](import.txt) Low i High OK, 64 fragmenty, 38 w korytarzu. Izolowana kopia projektu w katalogu dowodów, zmienione ścieżki wejść importera. Generator pominął asphalt_detail_photo z powodu braku zdjęcia w kopii. Low bez oceny wizualnej.
- [Testy GIS](tests.txt) poprzednio 92 zaliczone i 4 błędy. Rozszerzony zestaw po scaleniu 114 zaliczonych, 2 pominięte i 4 błędy. Cztery wskazane zestawy budżetowe bez porażek, błąd mediany 0238 nie powrócił.
- [Kontrola dróg](road_consistency_qa.json) 17 ostrzeżeń lane_blind_end, w tym 3 na trasie. Sprawdzić n2429664805 (trawa), n2849565830 (krawężnik), n2849565866 (za granicą E, lokalne E 1025,73 m). Poza trasą chodnik na pasie przy E −422,74 N 857,99 m. Bez potwierdzenia nie zmieniano overrides.

## Obrazy

High PC 2340 × 1080, [clear](clear.png) i [overcast](overcast.png) po 55/55 PNG. Obejrzano zestawienia 8 kamer trasy i 4 granic dla każdej pogody. Brak zmian wizualnych w źródłach, stąd jeden stan bazowy bez drugiej serii po poprawkach. Pełne PNG w katalogach clear i overcast obok zewnętrznej kopii raportu. SHA zdjęć 34/34.

Na Kuronia przy s0520 widać łuk i długą halę po prawej. Na Suchowolca przy s1213 i s1560 w miejscu widocznego na zdjęciach pasa drzew po prawej render pokazuje plac i rząd aut. Przy s2254 i s2600 na Zabłudowskiej brakuje widocznego na zdjęciach kreskowanego pasa rozdzielającego. Sprawdzić geometrię oznakowania i aktualność zagospodarowania przed korektą. Zdjęcia i kamery różnią się datą, pozycją, azymutem i polem widzenia, szczególnie przy s0867.

Od lewej zdjęcie Mapillary, clear, overcast. Zdjęcia pomniejszone, [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/). Numery według [manifestu](../../research/refs-bialystok-dojlidy-kolonia/manifest.csv).

### Kuronia s0173 • [fot. richlv, nr 22](https://www.mapillary.com/app/?pKey=801501177404304)

![Porównanie s0173](p0173.jpg)

### Kuronia s0520 • [fot. richlv, nr 3](https://www.mapillary.com/app/?pKey=1676821562519147)

![Porównanie s0520](p0520.jpg)

### Kuronia s0867 • [fot. d3mol3k, nr 23](https://www.mapillary.com/app/?pKey=769374491590849)

![Porównanie s0867](p0867.jpg)

### Suchowolca s1213 • [fot. d3mol3k, nr 9](https://www.mapillary.com/app/?pKey=321463887359163)

![Porównanie s1213](p1213.jpg)

### Suchowolca s1560 • [fot. d3mol3k, nr 29](https://www.mapillary.com/app/?pKey=804955738176070)

![Porównanie s1560](p1560.jpg)

### Suchowolca s1907 • [fot. strudel, nr 6](https://www.mapillary.com/app/?pKey=1158672022210608)

![Porównanie s1907](p1907.jpg)

### Zabłudowska s2254 • [fot. d3mol3k, nr 32](https://www.mapillary.com/app/?pKey=398807676296172)

![Porównanie s2254](p2254.jpg)

### Zabłudowska s2600 • [fot. strudel, nr 13](https://www.mapillary.com/app/?pKey=7973560626045756)

![Porównanie s2600](p2600.jpg)

## Dla lidera i codex-bialystok-integ2-s25

1. Uzupełnić region_catalog.json, wykonać eksport katalogu i sprawdzić widoczność w menu. Uzgodnić plan z dokładnością końców Dojlid Górnych (590359,682 wobec 590359,7), dostarczyć graf S. Pozostałe błędy dotyczą listy kandydatów przy Antoniuku i wpisu dw676-suprasl-02.
2. Zweryfikować cztery relacje, zaktualizować route_links i eksport runtime. Przejechać w playerze z Dojlid przez Kuronia i Suchowolca do Stoczni, następnie sprawdzić Skorupy i Dojlidy Górne oraz kierunki powrotne zgodnie z ograniczeniami. Sprawdzić alerty i Low.
3. Zmiany tej gałęzi po wznowieniu obejmują STATUS.md i dowody w artifacts/odbior-bialystok-dojlidy-kolonia-s25. Pliki wspólne i źródła kafla bez poprawek. Logi build.log, resume.log, materials.log, import.log i logi VQA pozostają w zewnętrznym katalogu zadania.
