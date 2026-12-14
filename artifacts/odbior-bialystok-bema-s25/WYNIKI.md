# Białystok Bema — DO POPRAWY

13.12.2026 · ADR 0365 · odbior-bialystok-bema-s25

Budowa offline zakończona. Nie zatwierdzać przejazdu zestawu, publikacji portali ani zlecenia. Brak importu Win64, VQA High clear/overcast przed i po oraz jazdy w playerze. Na C: pozostało 614 764 544 B przy kontroli. Prywatny projekt wymaga jeszcze wygenerowania [245 plików High](materials.log) i biblioteki Unity. Kabina LOD0 przeszła kontrolę. Slot heavy zwolniony.

## Wyniki przed i po scaleniu main

| Kontrola | Przed | Po |
|---|---|---|
| Cztery zestawy budżetowe | 76 OK, 1 FAIL | [77 OK](budgets.log) |
| build_world | 64 pary, błąd braku granic PRG | [done po 4201,8 s](rebuild.log), 64 pary, High 787 MiB, Low 310 MiB |
| Otoczenie | przerwane | [49 752 / 6793 trójkąty High / Low](far_field_qa.json) |
| Trasa | 29 węzłów, 1182 punkty | [1182 punkty, 2364 m](export2.log), wartości JSON zgodne z repo |
| Granice z grafami | 2, 38 dróg | 4, 85 dróg |

[Testy miasta](city.log) dały 23 OK i 1 FAIL w test_city_membership_and_seams. Dodatkowy pełny zestaw GIS uruchomiłem bez slotu heavy i przerwałem po wykryciu zmian w industrial-c. Przywróciłem trzy pliki tego regionu. [Niepełny log](gis-incomplete.log) nie stanowi wyniku całego GIS. gis.log pochodzi sprzed wznowienia.

## Szwy i integracja

| Sąsiad | Dróg | Na trasie | Przejścia profilu | FAIL / UWAGA |
|---|---:|---:|---:|---:|
| [W Starosielce](dw669-starosielce.md) | 14 | 1 | 3 | 0 / 0 |
| [N Antoniuk](bialystok-antoniuk.md) | 24 | 0 | 10 | 0 / 0 |
| [E Piaski](bialystok-piaski.md) | 23 | 2 | 11 | 0 / 0 |
| [S Wiadukt](dw669-wiadukt.md) | 24 | 0 | 14 | 0 / 0 |

seams.py zapisał kompletne JSON i Markdown przed błędem wypisania Δ w konsoli. Wszystkie cztery pary mają status UNVERIFIED w CSV. Brak Bema w aktywnym route_links.yaml. Dla codex-bialystok-integ2-s25 pozostaje odświeżenie CSV przez scripts/export-bialystok-seams.py po dodaniu grafów Antoniuka i Piasków, ponowienie testu miasta i kontrola portali w obu kierunkach. Menu i katalog pozostawiono bez zmian.

## Do weryfikacji w scenie

1. [84 wskazania spójności dróg](road_consistency_qa.json), z czego na trasie 5 strzałek bez wyjazdu i 5 ślepych zakończeń pasów. Zacząć od trzech strzałek w263565386 i wschodniej granicy w249649182. Tam detektor zgłasza koniec pasa przy E lokalnym 1024,35 m, a profil Piasków przewiduje przejście osi o 0,50 m. Sprawdzić ciągłość po załadowaniu sąsiada.
2. Poza trasą sprawdzić 5 przeszkód w pasie i 2 oznaczenia poza jezdnią. Osobno generator zgłasza 2 z 60 P-23 poza nawierzchnią i [7 ścian terenu powyżej 0,15 m](terrain_walls_qa.json), maksimum 0,386 m. Bez potwierdzenia w scenie nie wprowadzono overrides.
3. Po zapewnieniu miejsca w prywatnym stagingu pod slotem heavy wygenerować materiały przez wgpy.cmd, zaimportować Win64 i wykonać visual-qa High PC clear oraz overcast. Sprawdzić skrajnię tunelu Fieldorfa i dojazd od Składowej do 228404366. Nie aktywować pozostałych placów.

## Pary offline

[plan.py](plan.py) rysuje po lewej osie z drogi.csv (© OpenStreetMap contributors, ODbL 1.0), po prawej wybrane nawierzchnie i białe oznakowanie GLB High. Pomarańczowy punkt to pozycja kamery w rzucie. Nie pokazano wszystkich materiałów ani wysokości. Obejrzano trzy PNG.

![Rozdzielenie jezdni przed skrzyżowaniem](route_s0444.png)
![Dwie jezdnie w rejonie Fieldorfa](route_s0739.png)
![Kopernika i odgałęzienia](route_s1922.png)

[Zdjęcie M1](https://www.mapillary.com/app/?pKey=300845364844168) autor richlv, 28.07.2017, [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/), SHA zgodna z [manifestem](../../research/refs-bialystok-bema/manifest.csv). Na wschód wzdłuż Kopernika widać dwa pasy, podwójne oprawy w pasie rozdziału i mur przy drzewach. Rzut s1922 pokazuje rozdział jezdni i zmianę oznakowania przy wlocie. Zdjęcie wykonano dalej na zachód. Zgodność opraw, muru i koron pozostaje UNVERIFIED.
