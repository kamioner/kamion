# Podlasie 2 — DO POPRAWY

Stan po scaleniu lokalnego main fe26a4bc0 do gałęzi zadania. Próbka lidera obejmuje pięć miast (pierwsze pięć wierszy) oraz 15 kafli korytarzy S8, S19 i DK8. Wynik 14 PASS i 6 DO POPRAWY. PASS dotyczy badanej próbki kamer i danych. Pozostałe kafle mają ocenę szwów w seams.md, bez kwalifikacji Unity.

## Szwy offline

Przed scaleniem 134 manifesty, 106 szwów, 614 dróg i 4 FAIL. Po scaleniu 139 manifestów oraz Dojlidy, 108 szwów, 664 drogi, 191 wierszy PRZEJŚCIE i nadal 4 FAIL. Dojlidy z 104-096 mają 8 dróg i 0 FAIL. Magazyn przy sprawdzeniu nie zawierał manifestów 090-152 i 092-137 poza próbką.

1. Priorytet trasy 093-056 / 093-057, w404711351. Uzgodnić NMT na osi, 121,59 i 121,71 m, różnica 0,12 m.
2. 103-151 / 103-152, w794910760. Wyrównać wysokości 137,23 i 137,54 m, różnica 0,31 m.
3. 070-088 / 071-088, w97644336. Brak końca łańcucha po stronie 071-088 w tolerancji 5 m.
4. 070-089 / 070-090, w244948053. Brak końca po stronie 070-089 w tolerancji 5 m.

Dla obu urwanych dróg sprawdzić przycięcie grafu i zgodność identyfikatorów po obu stronach. Po regeneracji przez właścicieli kafli powtórzyć archive.py do 0 FAIL.

## Unity Win64 i zabudowa

Przy wznowieniu trzy pełne komplety i czwarty import. Zachowano poprzednie rendery 092-060, 092-136 i 071-088. Po wznowieniu uzupełniono 17 kompletów, w tym ponowiono przerwany High clear 105-089. Łącznie 20 IMPORT_RESULT OK, 80 zestawów 1920 × 1080, 4632 PNG. Dla każdej pary High/Low i clear/overcast liczba PNG zgadza się z liczbą wierszy kamer. W 80/80 przebiegów identyczne pliki SHA materiałów przed i po. Obejrzano plansze porównawcze próby z każdego wariantu i kafla oraz kadry tras High clear. Zapory mogą wynikać z granicy załadowanej sceny. Ich znaczenie dla ruchu wymaga przejazdu z sąsiadem.

BDOT ma 9502 punkty wewnętrzne obrysów w granicach orto. Wszystkie pokrywa raster trójkątów budynków High oraz Low. Na planszach widać m.in. zabudowę szeregową i garaże 059-112 oraz zagrody wzdłuż drogi 098-115. Nie stwierdzono brakującego skupiska w oglądanych wycinkach. Pokrycie punktów nie potwierdza pełnego obrysu, wysokości ani obecności wszystkich obiektów widocznych na orto. GeoJSON podaje liczbę cech pliku bez filtra punktów BDOT.

Kopie z magazynu w produkty/<kafel> obejmują 28 033 pliki danych, 25 387 914 423 bajty oraz manifesty. Wszystkie kopie zgodne z SHA-256 magazynu. Osobna kontrola źródła 098-115 wykazała niezgodność skrótu overrides.yaml z world_manifest.json przy pustych nadpisaniach (null i lista pusta). Potwierdzić pochodzenie lub odtworzyć produkt.

## Budżety i wyniki kafli

Kolumny p95 podają wyższą z dwóch wartości pogodowych dla liczby wywołań rysowania / trójkątów po doliczeniu instancji, bez dodatkowych przebiegów cieni. Percentyl po kamerach, zaokrąglony w górę. Wszystkie mieszczą się w progach D83 z docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE) High 2500 / 4 mln, Low 1600 / 1,5 mln. Są to estymacje edytora. Nie mierzono FPS, czasów klatek ani pamięci playera.

| Kafel | PNG | BDOT | High | Low | GeoJSON | High p95 | Low p95 | Wynik | Korekta |
|---|---|---|---|---|---|---|---|---|---|
| 092-060 | 244 | 1376 | 1376 | 1376 | 1464 | 981 / 1753270 | 411 / 345915 | PASS | — |
| 092-136 | 236 | 1221 | 1221 | 1221 | 1294 | 839 / 1294813 | 361 / 282134 | PASS | — |
| 071-088 | 244 | 1012 | 1012 | 1012 | 1148 | 930 / 1788363 | 408 / 325010 | DO POPRAWY | połączyć w97644336 z 070-088 |
| 076-126 | 236 | 1448 | 1448 | 1448 | 1966 | 1055 / 1675349 | 494 / 363385 | PASS | — |
| 059-112 | 252 | 1778 | 1778 | 1778 | 2058 | 1407 / 1826017 | 584 / 375901 | PASS | — |
| 097-117 | 264 | 182 | 182 | 182 | 188 | 413 / 1221881 | 234 / 239089 | PASS | — |
| 097-118 | 244 | 187 | 187 | 187 | 193 | 396 / 1027955 | 183 / 228983 | PASS | — |
| 097-119 | 260 | 245 | 245 | 245 | 260 | 505 / 1215674 | 250 / 267376 | PASS | — |
| 098-115 | 244 | 170 | 170 | 170 | 197 | 610 / 1185359 | 254 / 272432 | DO POPRAWY | uzgodnić SHA overrides.yaml |
| 070-090 | 212 | 318 | 318 | 318 | 349 | 414 / 1173030 | 184 / 245820 | DO POPRAWY | połączyć w244948053 z 070-089 |
| 069-089 | 216 | 52 | 52 | 52 | 58 | 314 / 928009 | 181 / 214078 | DO POPRAWY | s0040 zapora i pojazd na trasie, sprawdzić przejazd z sąsiadem |
| 069-087 | 204 | 178 | 178 | 178 | 211 | 458 / 1136342 | 234 / 266531 | PASS | — |
| 068-086 | 228 | 150 | 150 | 150 | 166 | 396 / 963441 | 194 / 199942 | DO POPRAWY | s0023 i s0038 urwana jezdnia, sprawdzić trasę i krawędź |
| 066-085 | 272 | 355 | 355 | 355 | 401 | 645 / 1357546 | 261 / 258688 | PASS | — |
| 064-084 | 208 | 71 | 71 | 71 | 77 | 238 / 942393 | 122 / 219620 | PASS | — |
| 106-090 | 196 | 135 | 135 | 135 | 143 | 268 / 744893 | 161 / 201266 | PASS | — |
| 105-089 | 216 | 57 | 57 | 57 | 68 | 267 / 925865 | 176 / 221851 | PASS | — |
| 104-087 | 220 | 87 | 87 | 87 | 97 | 596 / 1295916 | 306 / 266228 | PASS | — |
| 102-083 | 212 | 180 | 180 | 180 | 222 | 426 / 750877 | 198 / 203917 | DO POPRAWY | s0044 zapora, s0074 kamera w obiekcie, poprawić pozycję i sprawdzić przejazd |
| 102-081 | 224 | 300 | 300 | 300 | 350 | 617 / 1484533 | 260 / 302792 | PASS | — |

## Dowody i dalsze kroki

Katalog C:\Users\matma\Documents\Claude\kamion\artifacts\codex-podlasie-odbior2-s25 zawiera logi importów, <numer>/<tier>-<pogoda>/*.png, stats.csv, kontrola0–3.png, trasy0–1.jpg, review3/7/11/15/19.jpg, podlaskie-*.jpg (orto, obrysy BDOT, maska High), CSV punktów, seams.json i backup.log. Czarne pola po ostatniej kamerze na planszy tras są niewykorzystane.

Testy GIS budżetów 0221, typologii 0238, world_v31 i hero_bridge przeszły 77/77 w 169,75 s (tests.log). Odbiór bez napraw geometrii i bez osobnej regeneracji przed/po. Brak zmian śledzonych ustawień Unity. Pozostawiono zastane nieśledzone .meta. Slot heavy zwolniony. Lider powinien najpierw skierować do naprawy cztery pary szwów, następnie zlecić kontrolę przejazdu 068-086, 069-089 i 102-083 i uzgodnienie produktu 098-115.
