# Bacieczki Północ • DO POPRAWY

Gałąź odbior-bialystok-bacieczki-polnoc-s25, ADR 0374. Stan przed generacją. Brak zmian danych autorskich.

## Bramka offline

[Log pytest](offline.log) obejmuje cztery pliki budżetowe, testy Białegostoku, generatora ogólnego i szwów. 572 PASS, 1 FAIL. W test_typology_0238.py:524 mediana wysokości po odjęciu wysokości kondygnacji wynosi 1,39 m dla 56 315 rekordów ze wszystkich regionów. BASE_M wynosi 1,50 m, różnica 0,11 m przekracza próg <0,10 m. Lider GIS powinien sprawdzić kalibrację na aktualnym zbiorze. Brak podstaw do lokalnego korygowania wysokości.

## Szwy i przejazd

[Porównanie](szwy.csv) wykonane przez [graph.py](graph.py) dla granicznych węzłów dróg. Zgodne E/N i osm_way dla 19 z 20 wyjść. Maksymalna różnica z_terrain w 19 parach wynosi 0,00 m według zapisanych grafów. Nie mierzy to wysokości koliderów.

| Strona | Sąsiad | Zgodne / wyjścia | Próba w Win64 |
|---|---|---|---|
| E | Zawady Zachód | 4/4 | UNVERIFIED, oba końce trasy |
| S | Kleeberga | 10/10 | UNVERIFIED, sprawdzić zapory 552414357 i 707108023 |
| N | Leńce | 5/5 | UNVERIFIED |
| W | Dobrzyniewo | 0/1 | brak grafu sąsiada, Spacerowa 260806576 |

[Trasa wejściowa](graph.log) ma 1034,06 m i 518 próbek. Pierwszy i ostatni punkt wychodzą za E o 1,591 i 1,044 m. W Data/Streaming/route_links.yaml brak kafla, wszystkie cztery relacje mają status UNVERIFIED w CSV kandydatów. Nie wykonano przejazdu przez aktywne portale.

Dla codex-bialystok-integ2-s25 pozostaje uzupełnić zachodni graf, zweryfikować dostępność sąsiadów w katalogu, menu i zestawie buildu, włączyć sprawdzone połączenia w route_links i wykonać przejazd w obu kierunkach z kontrolą streamingu oraz zapór. Nie otwierać prywatnego wjazdu do oczyszczalni.

## Materiał odbiorowy

[Staging](stage.log) obejmuje 15 plików w izolowanej kopii pod o/. Build, eksport, import i pary High clear/overcast oczekują na slot. Referencje O01, O03, O09, O21, O29 i O30 z research/refs-bialystok-bacieczki-polnoc/ pozwalają ocenić układ dróg z góry. Zdjęcia M wykonano poza kaflem.
