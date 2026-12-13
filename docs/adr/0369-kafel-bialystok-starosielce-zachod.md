# ADR 0369 — Starosielce Zachód, połączenie z Elewatorską

Status roboczy. Odbiór par kafli pozostaje otwarty.

## Decyzja

Generujemy cały prostokąt EPSG:2180 [770827, 591103, 772875, 593151], również poza PRG, z powiatów 2061 i 2002. Kotwica [771851, 592127, 127.61], PL-EVRF2007-NH. Pin NMT 2022 wynika z planu wejść. Zachowujemy niezależność źródeł od konfiguracji menu.

Trasa kontrolna biegnie ze wschodu ul. Popiełuszki przez kierunkowe łączniki do Elewatorskiej i północnego szwu. Dwa punkty via utrwalają wybór w route_endpoints.json. Odcinek sprawdza ciągłość osi między DW669 a Porosłami. Dojazdu pod rampę nie włączamy do zleceń do czasu sprawdzenia bramy, oznakowania i obwiedni zestawu. Wybór kandydata i pomiary opisuje [raport](../../artifacts/bialystok-starosielce-zachod/WYNIKI.md).

## Konsekwencje

Pozostawiamy geometrię NMT bez ręcznego wyrównywania różnicy z DW669. Filtr ADR 0292 po stronie Porosłów odcina pętlę 248109972. Jednostronne usunięcie pełnej krawędzi 370,06 m również na tym polu usunęłoby drogę obsługującą strefę. Do decyzji lidera pozostaje wspólne przycięcie lub przywrócenie końców na szwie z kontrolą zapór. Do odbioru konieczne powtórzenie pomiarów par i przejazd w Win64.
