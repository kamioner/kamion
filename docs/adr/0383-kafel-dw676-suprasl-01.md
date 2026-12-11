# ADR 0383 — kafel DW676 Supraśl 01

Status: proponowany. Odbiór po stronie lidera etapu 4.

## Decyzja

- Generujemy pełne pole `(1,1)` w EPSG:2180, `[779019, 597247, 781067, 599295]`. Powiat 2061 i dodatkowo 2002. Kotwica `[780043, 598271, 143.09]`, Z z NMT PL-EVRF2007-NH. NMT 2025 według zaakceptowanego planu i pinu Wygody. Ortofoto służy do QA.
- Trasa kontrolna po Raginisa S → E łączy `1225165147` z `1328547583` przez `n12254822599`. Autorskie końce zachowują współrzędne planu etapu 4 i dopasowują się do wygenerowanych węzłów granicznych. Powrót E → S jest osobną dwupasową jezdnią `249686131`. `no_standalone_start` pozostaje aktywny zgodnie z konwencją ADR 0231. Odbiór w kabinie wymaga połączenia Wygody, 01 i 02.
- Zachowujemy istniejące `steep_seam_shear` na way `319619514` z ADR 0319. Punkty QA obejmują narożnik DW676, Wysockiego, Krzywoustego, Czerwonego Kapturka, Białostocką i plac.
- Na W wykryto Nadawki `207984398` (E 779019, N 599109,695). Na S 18 przecięć grafu, na E 12, na N 2. Po weryfikacji SHA archiwalnych wysokości zmierzono maksimum |ΔZ| 0,70 mm na S i 0,85 mm na W (po 2049 próbek). W planie 02 dwa wspólne arkusze NMT mają identyczne SHA; wynik E wymaga produktu sąsiada.

## Ronda i dojazd HGV

Way `513377576` jest odcinkiem ronda w kaflu 02. Oś leży co najmniej 403,192 m na wschód od szwu 01 i ma 0 m przecięcia z 01. Odległość 13,337 m z planu dotyczy bliższego ronda, którego obwiednia w OSM jest rozbita na `1316349874`, `1324881300`, `1324881301`, `1324881305`. Obejrzane ortofoto dalszego ronda pokazuje wyspę i geometrię ramion zgodną orientacyjnie z OSM. Ortofoto przy szwie pokazuje starszy stan skrzyżowania bliższego ronda. Oba ronda odbierać w kaflu 02, z pokazaniem dojazdu z 01.

Miasto potwierdza dwie jezdnie po dwa pasy na Raginisa po przebudowie. Bieżący wykaz ograniczeń tonażowych PZDW nie wymienia DW676. Komplet znaków i przejazd zestawu pozostają `UNVERIFIED`. [Zakończenie przebudowy Raginisa](https://www.bialystok.pl/pl/aktualnosci/przebudowa-ulicy-raginisa-zakonczona.html), [wykaz PZDW](https://www.pzdw.bialystok.pl/?page_id=38).

`236399421` obejmuje 186 941,19 m² terenu przemysłowego w polu. Obejrzane ortofoto i graf pokazują wewnętrzne drogi obsługowe. Część, w tym `229271472`, `229271473`, `229271474` i `275335220`, ma `access=private` w przypiętym PBF oraz w odczycie API OSM z 11.12.2026. Operacyjny wybór bramy, uprawnienie do wjazdu, wymiary, dopuszczalny tonaż i obwiednia zestawu podczas skrętu pozostają `UNVERIFIED`. Nie aktywowano oferty.

## Dowody

Raport odbioru i polecenia w `artifacts/dw676-suprasl-01/WYNIKI.md`. Dane odniesienia: [plan etapu 4](../../Data/Plans/d67-etap4/PLAN.md), © OpenStreetMap contributors (ODbL 1.0), GUGiK (NMT i ortofoto). Integrację streamingu, katalogu, wariantu builda i oznakowania odbiera lider.
