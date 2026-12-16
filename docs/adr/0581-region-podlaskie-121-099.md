# ADR 0581 — Skroblaki, podlaskie-121-099

Karta 195, siatka ADR 0203 (21, −1). Według procedury ADR 0166 budujemy kafel przejazdowy W–E po DK65. W EPSG:2180 od [819979, 593391.021] przez 279996640 i 1598901997 do [822027, 593752.701]. Zależność W to karta 192. Kotwica [821003, 594175, 158.19] w PL-EVRF2007-NH.

## Podstawa decyzji

OSM Geofabrik podlaskie-261108 © OpenStreetMap contributors ODbL, way 209629106. Dwa pasy, asfalt, 11,5 t/oś. Brak tagów hgv, oneway i construction na way. 50 km/h i 4,5 m z generatora to wartości domyślne, rzeczywiste ograniczenia i stan robót UNVERIFIED. GUGiK BDOT10k 2002, NMT 2025 i orto 2024 według indeksów wave-offline. Orto potwierdza łuk, dwa wloty i zatokę po południowej stronie przy 8205176860. Punkty QA obejmują te miejsca i oba szwy DK65.

Najbliższy obrys leży 41,96 m od osi DK65. Na południowym dojeździe 379017980 domy mają centroidy 18–26 m od osi, zabudowa gospodarcza sięga 72 m. Grupy przy południowym szwie i ok. 250 m wzdłuż drogi rozdzielają pola i drzewa. Przy północnej granicy widać wąskie parcele i dojazdy przez zaplecza. Brak podstaw do powielania regularnej pierzei lub przypisywania funkcji 21 obrysom OSM yes. Zachowujemy obrysy źródłowe bez korekt ręcznych.

Dowody GIS i komendy odtworzenia w artifacts/tile-podlaskie-121-099-s25/WYNIKI.md. Odbiór z kabiny po uzgodnieniu importu Win64.

## Kontrola po wygenerowaniu

Oba kierunki przechodzą przez cztery węzły. Zakaz skrętu w lewo 19145907 dotyczy węzła 279996624 poza polem. Zachodni szew z 120-099 przeszedł porównanie dwóch dróg. Dwie próbki poza rdzeniem wymagają testu w streamingu. W zestawieniu orto–GLB nie widać poszerzenia zatoki. Generator przypisał 21 modelom klasę office bez potwierdzenia funkcji w danych. Obie rozbieżności pozostają do korekty po weryfikacji przez lidera.
