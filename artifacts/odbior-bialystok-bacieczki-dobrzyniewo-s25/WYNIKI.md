# Bacieczki – Dobrzyniewo • DO POPRAWY

Import Win64 zakończony. Odbiór jazdy i wyglądu pozostaje otwarty. Nie zmieniano geometrii, overrides ani plików wspólnych.

## Bramka offline

[Pytest](pytest.txt) — 97 zaliczonych, 3 błędy. Uruchomiono testy z tests/gis dla bialystok_full, region_generic_0166, route_links_s23, budget_0221, typology_0238, world_v31 i hero_bridge. Budżet 0221, world_v31 i hero_bridge przeszły. Mediana wysokości po odjęciu kondygnacji wynosi 1,37 m dla 57 969 obiektów wobec BASE_M 1,50 m (tolerancja <0,10 m). [Bez kafla](median.txt) nadal 1,38 m dla 57 640 obiektów. Lider powinien sprawdzić kalibrację na rozszerzonym zbiorze. Na DW678 wykryto różnicę 0,213 m przy limicie 0,10 m i 5 próbek kół poza twardą nawierzchnią na dw678-06-to-krywlany. Oba błędy poza kaflem.

## Integracja dla codex-bialystok-integ2-s25

[Odczyt grafów i NMT](check.txt). Odtworzono 2049 × 2049 próbek NMT 2025 z identycznym SHA-256. Trasa z repozytorium ma 2141,28 m i 1071 punktów. Biegnie z południa na północ. Brak aktywnego wpisu kafla w Data/Streaming/route_links.yaml. Kandydaci E i S są UNVERIFIED. Bez aktywnych połączeń nie potwierdzono przejazdu zestawem.

| Granica | Pary XY | Kafel minus sąsiad, teren | Co sprawdzić |
|---|---:|---|---|
| S Knyszyńska | 6/6 | −0,09 do +0,21 m | Połączyć 1393121148 (+0,04 m), sprawdzić pobocza 310632174 (+0,21 m) |
| E Bacieczki Północ | 1/1 | 0,00 m | Spiąć 260806576. Nie kierować tras przez bramę oczyszczalni |
| W DK65-02 | 1/1 | brak z_terrain sąsiada | Zweryfikować 552900552 i dodać kandydata po sprawdzeniu przejezdności |
| N | 7 portali | UNVERIFIED | Ustalić kontynuację Królewskiej 260806577 |

Wysokości dotyczą węzłów terenu. Uskok nawierzchni, koła naczepy i streaming wymagają przejazdu. Po odbiorze uwzględnić kafel w katalogu, menu i liście aktywnych regionów.

## Referencje

Po lewej ORTO GUGiK z 27.05.2024, po prawej ten sam wycinek z osią grafu (turkus) i trasą (żółty). 24 pary O01–O24 w kolejności wierszami. Źródła Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl), © OpenStreetMap contributors, ODbL. Szczegóły w research/refs-bialystok-bacieczki-dobrzyniewo/manifest.csv. To kontrola danych wejściowych. Rendery i porównania poniżej.

![Przegląd par](index.png)

[O05](O05.png) pokazuje przesunięcie wlotów Pogodnej. Na [O09](O09.png) trasa przecina rzekę po osi przeprawy, rodzaj bruku 202116315 pozostaje UNVERIFIED. [O16](O16.png) wymaga kontroli zwężenia 903821418–76084099–903821416, zaniku linii osi i warunków mijania. ORTO nie rozstrzyga organizacji ruchu. Brak podstaw do korekty szerokości.


## Wynik Win64 i VQA High

[Budowa](build.log) i [eksport](export.log) w prywatnej kopii run pod opisanym katalogiem artifacts. Katalogi wyjściowe projektu pozostały nietknięte. Przed budową brak świata dla kafla, po budowie 64 fragmenty GLB na poziom, High 446 MiB, Low 175 MiB. Trasa przed i po 1071 punktów, 2141,28 m, dane JSON zgodne. 24 węzły trasy. KRTG ma 7 składowych, 17 z 93 węzłów poza główną, m.in. Turkusowa i Zielona. [Import](import-summary.txt) objął 64 fragmenty, w tym 29 w korytarzu. Estymacja importera Low 70,9 MB, High 154,0 MB. To pomiar zasobów w edytorze. Brak pomiaru FPS w playerze. Brak opcjonalnego zdjęcia asphalt_detail_photo.

Pierwsza budowa wymagała uzupełnienia wejść PRG. Pierwszy import przerwała długość ścieżek Windows. Ponowienie przez tymczasowe K: do run zakończone OK. Manifest far-field przeniesiono z Data/SourceManifests do dowodów, a prepare.ps1 kopiuje teraz ten katalog. Slot heavy zwolniony. Testy offline uruchomiono przed przydziałem slotu. Wszystkie wywołania build_world i Unity odbyły się pod heavy.

High PC, lewa kolumna clear, prawa overcast. Po 53/53 PNG bazowe i po 5/5 dodatkowych w dwóch iteracjach, 126 renderów łącznie. Przed korektą [kamera południowa w naczepie](extra-before.png), po podniesieniu z 2,5 do 8 m nad NMT (WORKING_VALUE) widać zaporę. Zmieniono tylko kamerę odbiorową. Nie było drugiej wersji geometrii.

![Most w obu kierunkach, wlot, południe i północ](final.png)

1. **Blokada przejazdu.** W samodzielnej scenie zapory na trasie S i N oraz na W. Na E widać kontynuację drogi. Kamera edge-south trafia na 562860434, a edge-north na 99899791. Właściwe końce trasy pokazują qa-south i qa-north. Nie wykonano przejazdu przez szwy. Lider powinien po aktywacji połączeń załadować sąsiadów, sprawdzić usuwanie zapór, rzędne obu jezdni, prowadzenie kół i tor naczepy w obu kierunkach.
2. **Most 76084099.** W roads_qa.json łańcuch 1393121148 ma most 45,50 m, 2 pasy i 6,5 m szerokości w modelu. Render pokazuje linię przerywaną. O16 i opis źródeł wskazują zanik osi i jeden pas. Ustalić aktualny przekrój, pierwszeństwo i obsługę ruchu wahadłowego przed zmianą 903821418/76084099/903821416. Na brukowanym 202116315 (26,20 m) widać odcinki białej osi mimo opisu bez linii. Sprawdzić regułę malowania.
3. **Wloty.** [Kontrola](road_consistency_qa.json) wykryła 5 lane_blind_end, w tym 1 na trasie przy 2559220427, 249298661 → 785100377, kerb. Sprawdzić tor skrętu. Przy qa-kerb widoczna pionowa krawędź placu po prawej. Na s1375 krzew przecina ogrodzenie. Na s1681 pobocze ma równy krawężnik i mniej zieleni niż na historycznym zdjęciu. Sprawdzić aktualność przed korektą.

![O16 i widok na most](ref-O16.png)
![Zabudowa i pobocze](ref-7451024.png)
![Łąki przy przeprawie](ref-8405936.png)

Fotografie Athantor, Wikimedia Commons, [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0), pomniejszone. [Źródła i daty](manifest.csv). Azymuty UNVERIFIED, porównanie kontekstu, bez dopasowania perspektywy. [Odległości kamer od środków ORTO](pairs.txt) wynoszą 5–58 m po zaokrągleniu. Pary [153](route-s0153.png), [458](route-s0458.png), [764](route-s0764.png), [1070](route-s1070.png), [1375](route-s1375.png), [1681](route-s1681.png), [1987](route-s1987.png).

![Trasa południe](qa0.png)
![Trasa północ](qa1.png)
![Krawędzie E N S W](qa2.png)
