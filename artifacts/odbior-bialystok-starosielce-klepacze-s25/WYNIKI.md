# Starosielce – Klepacze | DO POPRAWY

13.12.2026 · ADR 0381 · Win64, High. Nie aktywować zlecenia. Brak przejazdu zestawem w playerze. W projekcie zaimportowano tylko ten kafel. Obie relacje są wyłącznie w CSV kandydatów jako UNVERIFIED. Aktywny route_links.yaml nie łączy tych scen. Samodzielna scena ma zapory widoczne na ujęciach ciężarówki.

## Wyniki przed i po

- WIP przed scaleniem obejmował staging 16 plików, build_region, 77 zaliczonych testów budżetowych i 3 ogólne. Po scaleniu cztery moduły budżetowe dały 75 zaliczonych i 2 pominięte. Łącznie z testami miasta 98 zaliczonych, 2 pominięte i 1 błąd [retest.log](retest.log). Po eksporcie testy miasta ponownie dały 23 zaliczone i ten sam błąd [after.log](after.log).
- Przed budową brak osm_context.json. Po build_world --context powstały 64 GLB, High 508 MiB, Low 215 MiB. [Generator](context.log) nie wykrył ścian terenu powyżej 0,15 m. [Eksport](export.log) dał 680 punktów na 1360 m bez zmiany treści route_start.json. [Import Win64](import.log) zakończył się OK dla 64 fragmentów, 20 w korytarzu. Raport importera podaje 210,5 MB High i 105,5 MB Low. Pominięto warstwę asphalt_detail_photo z powodu braku zdjęcia.
- Przed importem brak sceny i PNG. Po imporcie obejrzano plansze wszystkich 51 ujęć na pogodę [clear](all-clear.jpg) i [overcast](all-overcast.jpg). Pełne PNG w podkatalogach clear i overcast centralnego katalogu dowodów. Jedna wersja geometrii, bez zmian authored i bez drugiego przebiegu po poprawkach.

## Szwy i ryzyka

[Pomiary przed](seams.csv) i [po](seams-after.csv) identyczne. Różnice dotyczą z_terrain sąsiada względem kafla. Pomiar nie obejmuje kolizji ani wysokości siatki jezdni.

| Szew | Zgodne XY | Droga na trasie | ΔZ na trasie | Maks. bezwzględne ΔZ |
|---|---:|---|---:|---:|
| N Starosielce Zachód | 7/7 | Wodociągowa 196782691 | 0 cm | 0 cm |
| E DW669 Paderewskiego | 14/14 | Kolejowa 322857121 | −3 cm | 29 cm na 37745825 |

1. Sprawdzić [5 zgłoszeń na trasie z 10 ogółem](road_consistency_qa.json). Krawężnik na jezdni przy j:n13959909096:corner2 i urwany pas na N, dwa urwane pasy przy skrzyżowaniu oraz jeden na E. Po wczytaniu sąsiadów sprawdzić, które końce pasów nadal są ślepe. W obu pogodach na edge-east trawa wchodzi na asfalt i zanika krawężnik. Kamera granicy nie potwierdza stanu przejazdu po załadowaniu DW669.
2. Integrator codex-bialystok-integ2-s25 powinien odświeżyć CSV przez scripts/export-bialystok-seams.py. Pole missing_graphs jest nieaktualne m.in. dla Antoniuk–Bema i Klepacz. Powtórzyć test_bialystok_full.py:35. Przygotować w katalogu i konfiguracji streamingu obie relacje do testu, zaimportować sceny sąsiadów i przejechać zestawem od N przez Niewodnicką do E w Win64. Sprawdzić kontakt kół, zapory, znakowanie, minirondo i ograniczenia masy przed udostępnieniem w menu. Dopuszczalność zestawu pozostaje UNVERIFIED.
3. Nie zmieniano wspólnych plików integracji. W commitach odbioru tylko STATUS.md i dowody. Lokalne produkty generated, manifest far-field, graf nawigacji i nowe pliki .meta pozostają poza commitem.

## Porównania

Po lewej ortofoto GUGiK 2024, po prawej clear i overcast. Okna dobrano według najbliższego środka do pozycji kamery. Widok pionowy i perspektywa mają różne pola widzenia. SHA-256 pięciu okien sprawdzono z manifestem research/refs-bialystok-starosielce-klepacze. Materiał do analizy, LEGAL_REVIEW_REQUIRED.

[136 m O15](O15.jpg) i [408 m O17](O17.jpg) pokazują luźną zabudowę. Na renderach pobocza są zbyt jednolite, brakuje zróżnicowania dojazdów. [680 m O19](O19.jpg) oddaje zagęszczenie działek. [952 m O11](O11.jpg) pokazuje szerokie skrzyżowanie, bez podstaw do potwierdzenia oznakowania. [1224 m O22](O22.jpg) zachowuje prostą ulicę między posesjami. Sprawdzić powtarzalność ogrodzeń i szpalerów.

![O11, O15, O17, O19, O22](pairs.jpg)

K01–K03 to kontekst poza szwem E, brak zdjęć ulicznych w kaflu. Jasne domy i strome dachy są zbliżone. K01 nie potwierdza dzisiejszej nawierzchni. [K01 Kolejowa](https://commons.wikimedia.org/wiki/File:Podlaskie_-_Choroszcz_-_Klepacze_-_Kolejowa.JPG) Krzysztof Kundzicz, miniatura [CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/). K02 i K03 Rakoon, CC0, ta sama posesja. Źródła w manifest.csv pakietu referencji.

![K01–K03 oraz Kolejowa High overcast](K.jpg)

![Trasa i granice clear](clear.jpg)
![Trasa i granice overcast](overcast.jpg)
