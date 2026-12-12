# Bacieczki – Dobrzyniewo • DO POPRAWY

Stan przed importem. Odbiór jazdy i wyglądu pozostaje otwarty. Nie zmieniano geometrii, overrides ani plików wspólnych.

## Bramka offline

[Pytest](pytest.txt) — 97 zaliczonych, 3 błędy. Uruchomiono testy z tests/gis dla bialystok_full, region_generic_0166, route_links_s23, budget_0221, typology_0238, world_v31 i hero_bridge. Trzy ostatnie poza typologią i budżet 0221 przeszły. Mediana wysokości po odjęciu kondygnacji wynosi 1,37 m dla 57 969 obiektów wobec BASE_M 1,50 m (tolerancja <0,10 m). [Bez kafla](median.txt) nadal 1,38 m dla 57 640 obiektów. Lider powinien sprawdzić kalibrację na rozszerzonym zbiorze. Na DW678 wykryto różnicę 0,213 m przy limicie 0,10 m i 5 próbek kół poza twardą nawierzchnią na dw678-06-to-krywlany. Oba błędy poza kaflem.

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

Po lewej ORTO GUGiK z 27.05.2024, po prawej ten sam wycinek z osią grafu (turkus) i trasą (żółty). 24 pary O01–O24 w kolejności wierszami. Źródła Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl), © OpenStreetMap contributors, ODbL. Szczegóły w research/refs-bialystok-bacieczki-dobrzyniewo/manifest.csv. To kontrola danych wejściowych. Brak renderów Unity.

![Przegląd par](index.png)

[O05](O05.png) pokazuje przesunięcie wlotów Pogodnej. Na [O09](O09.png) trasa przecina rzekę po osi przeprawy, rodzaj bruku 202116315 pozostaje UNVERIFIED. [O16](O16.png) wymaga kontroli zwężenia 903821418–76084099–903821416, zaniku linii osi i warunków mijania. ORTO nie rozstrzyga organizacji ruchu. Brak podstaw do korekty szerokości.
