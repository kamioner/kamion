# Bagnówka – Sowlany | DO POPRAWY

Brak przejazdu w playerze Win64 przez którykolwiek z trzech szwów. Kafel występuje jedynie w [CSV kandydatów](candidates.txt), bez aktywnego route_links w YAML i zasobie runtime. Nie dopuszczać zlecenia przemysłowego zgodnie z ADR 0378.

## Co sprawdzono

- Prywatny staging, 161 węzłów, 172 krawędzie, 475 budynków. [Kontrola, build_world i eksport](times.txt) zakończone kodem 0. [Import Win64](import.log) High 193,7 MB według WORLD_MEMORY. Braki PBR High spadły z 245 do 0 po uzupełnieniu zasobów.
- Wykorzystano ukończone przebiegi z 12.12 sprzed scalenia 3eb041b17. Merge nie zmienił źródeł kafla. Bez zmian geometrii i bez drugiego renderu po merge. High 2340 × 1080, 54 PNG na pogodę. Obejrzano po 8 kamer trasy i 4 krawędzie na planszach. To pomiar edytora, FPS playera UNVERIFIED.
- Przed scaleniem [76/77 budżetów](budget.log), osobno [3/3 GIS](region.log). Po scaleniu [80/80](retest.log) w test_region_generic_0166 i czterech wymaganych zestawach budżetowych, w tym 0238. Test ogólny kamer używa Dojlid. Kontrole Sowlan obejmują eksport, obwiednię i szwy.
- Dodatkowo [23/24 miejskie](city.log). test_bialystok_full.py:35 wykrył nieaktualny CSV, pierwsza różnica Antoniuk–Bema w ostatniej kolumnie.

## Szwy i działania dla codex-bialystok-integ2-s25

Po ponowieniu 12 dróg, 0 FAIL statycznych. [Szerokości z prywatnego roads_qa](widths.csv) uzupełniają N/D po stronie Sowlan w raportach. Różnice osi i wysokości dotyczą sieci oraz NMT.

| Sąsiad | Drogi | Na trasie | Wynik i potrzebna kontrola |
|---|---:|---:|---|
| [Pieczurki–Grabówka](bialystok-pieczurki-grabowka.md) S | 5 | 1 | w81710303, 6,5 m, Δ osi 0,006 m, ΔZ 0 m. W pierwszej kolejności sprawdzić styk kolizji obu scen. |
| [DW676 Supraśl 03](dw676-suprasl-03.md) N | 2 | 1 | w305071598, 6 m, Δ osi i ΔZ 0 m. Trasa sąsiada biegnie W–N. Potrzebny dojazd od S. |
| [Bagnówka](bialystok-bagnowka.md) W | 5 | 0 | Kamera edge-west pokazuje zaporę. Wyznaczyć przejezdny wlot i trasę testową poza osią S–N. |

[Obwiednia](check.log) na 2353,3 m wykazała 0 kolizji i jedną próbkę bez powierzchni. Początek w EPSG:2180 (783712,979, 595198,847) wypada 0,153 m za granicą S. Koniec Pieczurek (783712,982, 595198,894) leży około 0,047 m od niego. Bez ręcznego przesunięcia pasa. [Pięć zakończeń](road_consistency_qa.json) poza trasą, najbliższa próbka odległa o 23,14 m. Wymagają kontroli wlotów bocznych.

Integrator powinien odświeżyć CSV przez scripts/export-bialystok-seams.py, ponowić test miejski, przygotować połączenia i zasób runtime oraz wykonać przejazdy w obu kierunkach z załadowanymi sąsiadami. Przed aktywacją w katalogu i menu potwierdzić manifest i obie sceny w projekcie integracyjnym. Nie zmieniano wspólnych plików ani overrides.

## Porównanie z terenem

Po lewej zdjęcia Rakoon, Wikimedia Commons, CC0 z [manifestu](../../research/refs-bialystok-bagnowka-sowlany/manifest.csv), sprawdzone SHA256. Po prawej High. Azymuty zdjęć UNVERIFIED. Porównanie charakteru ulic, bez założenia identycznego punktu widzenia.

### Przemysłowa 147 m
Ogrodzenie i teren hali czytelne. Ujęcie wzdłuż drogi nie potwierdza szerokości ani dostępności bramy. Zdjęcie 148498764 przycięte do wjazdu.

![Przemysłowa clear](pair-0147-clear.jpg)
![Przemysłowa overcast](pair-0147-overcast.jpg)

### Świętego Marka 736 m
Niska zabudowa, chodnik i ogrodzenia odpowiadają zdjęciu 148498752. W grze powtarzają się jasne szczyty i podobne dachy. Warto zróżnicować fronty po sprawdzeniu konkretnych działek.

![Świętego Marka clear](pair-0736-clear.jpg)
![Świętego Marka overcast](pair-0736-overcast.jpg)

### Karakule 2208 m
Zachowany kontrast łąki i lasu. Przy drodze brakuje wysokich traw i nieregularnego podszytu widocznych na 148485173.

![Karakule clear](pair-2208-clear.jpg)
![Karakule overcast](pair-2208-overcast.jpg)

## Kamery kontrolne
Kolejno E, N, S, W i rosnący kilometraż od 147 do 2208 m. [Pozycje](control_cameras.json), [log clear](clear.log), [log overcast](overcast.log).

![High clear](clear.png)
![High overcast](overcast.png)
