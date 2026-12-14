# Dojlidy / Izabelin — DO POPRAWY

Kafel działa osobno. Odbiór przejazdu Win64 pozostaje otwarty. W wersji po scaleniu eb4c7c7ca region występuje w region_catalog.json, ale nie występuje w tile_graph.json ani w żadnym z 65 wpisów route_links.json. Nie wykonano przejazdu przez szwy. Nie zmieniano danych kafla, menu ani zasobów wspólnych.

## Wyniki i porównanie

- WIP sprzed scalenia obejmuje prywatny build_region, build_world z kontekstem i eksport 406 punktów na 810 m. Po scaleniu dane źródłowe kafla bez zmian. Wykorzystano te same produkty, bez powtórnej generacji na nowym main. [Przebieg](run.txt), [świat](world.log), [eksport](export.log).
- Pierwsze testy 149/151. Po scaleniu 94/94 w węższym zestawie obejmującym test_budget_0221, test_typology_0238, test_world_v31, test_hero_bridge oraz test_dojlidy_0179 i 0242. Oba poprzednie błędy ustąpiły. [Przed](tests.log), [po](retest.log).
- CC0 z 80 braków do 0. Po wyczerpaniu C: przeniesiono staging na D:. Pominięto opcjonalny asphalt_detail_photo z powodu braku zdjęcia. [Win64](win64.txt) Low i High, 64 fragmenty, 11 w korytarzu, pamięć świata odpowiednio 86,2 i 193,0 MB według importera.
- [Wyniki Unity](results.txt). Po błędzie nazwy WorldC użyto World_bialystok-dojlidy-izabelin_High. Przed i po to dwie serie tej samej sceny bez edycji, po 49 kamer na pogodę. Zgodne SHA256 miało 20/49 clear i 22/49 overcast. Nie stwierdzono poprawy geometrii. [Skróty oryginałów](png.sha256). Oryginały 196 PNG i pełne logi w D:\odbior-bialystok-dojlidy-izabelin-s25\evidence. W raporcie miniatury i plansze.

## Obrazy

Od góry 135, 405 i 675 m Mickiewicza. Od lewej pobliskie wycinki G20, G21, G24 z pakietu refs (GUGiK 2024, wyłącznie QA, LEGAL_REVIEW_REQUIRED), High clear i overcast. Perspektywy różne. Pozycje kamer względem kotwicy w generated/control_cameras.json. Źródła w research/refs-bialystok-dojlidy-izabelin/manifest.csv.

![Mickiewicza](pary.jpg)

Prosta jezdnia 1+1 i oddzielny ciąg po lewej odpowiadają układowi z karty. W renderze korony zostawiają nad jezdnią szeroki pas nieba, podczas gdy na ortofoto prawie zasłaniają asfalt. Widać powtarzalne pnie i jasny grunt bez zwartego podszytu. Sprawdzić zasięg koron oraz szerokość i oznakowanie drogi rowerowej przed zmianą ustawień. Brak pomiaru uzasadniającego lokalne przesunięcie osi.

[Przed clear](przed-clear.png) · [Przed overcast](przed-overcast.png) · [Po clear](po-clear.png) · [Po overcast](po-overcast.png)

![G01 Olmonty, G16 Olmoncka, G19 i G24 Mickiewicza z oknami GIS](atlas.png)

Na zachodzie widoczne ogrodzenia i domy. Na E i N w scenie pojedynczej kończą się linie i otoczenie drogi. Kamera edge-east pokazuje zabudowę, więc nie potwierdza wylotu Mickiewicza. Na s0675 w obu pogodach widać zamknięcie drogi zgodne z mechanizmem WorldEdgeBuilder. Zniknięcie po załadowaniu sąsiada UNVERIFIED.

![Wycinek s0675](koniec.png)

## Szwy i zadania dla codex-bialystok-integ2-s25

[Kontrola offline](all.md) rozszerzona z dwóch do trzech szwów, 11 dróg, 0 FAIL, 0 UWAGA. Dwa przejścia po 0,25 m na w208415200 i w208413730. Pomiary Z dotyczą terenu, bez porównania nawierzchni obu GLB.

| Sąsiad | Droga | Δ osi | Z terenu w m | Przejazd |
|---|---|---:|---|---|
| N Dojlidy | 977514050 | 0 m | 156,96 / brak | UNVERIFIED |
| E Dojlidy Górne | 977514049 | 0 m | 156,71 / 156,71 | UNVERIFIED |
| W Krywlany-Olmonty | 1390698138 | 0 m | 145,42 / 145,42 | UNVERIFIED |

1. Uzupełnić graf streamingu i połączenia N–E przez Mickiewicza. Osobno sprawdzić W–Olmoncka. Nie łączyć obu ciągów przez las. Zweryfikować dostępność w menu po integracji.
2. Załadować sąsiadów, zmierzyć wysokość jezdni po obu stronach, zwłaszcza N. Przejechać zestawem w obu kierunkach, udokumentować zniknięcie zapór, ciągłość oznakowania i brak uskoku. ADR 0377 pozostaje otwarty.
3. [Trasa](obstacles.log) ma 0 kolizji, 0 przeszkód wizualnych i 0 braków nawierzchni w analizie offline. [Poza trasą](road_consistency_qa.json) sprawdzić dwa zakończenia pasa w210218195 i w208415200 oraz obstacle_in_lane na w1447656739 przy E. Bez potwierdzenia nie wprowadzono authored_overrides.
