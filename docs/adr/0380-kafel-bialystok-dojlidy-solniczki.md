# ADR 0380 — Białystok, Dojlidy / Solniczki

Status proponowany. Odbiór offline częściowy. Powiązane ADR 0203, 0209, 0275, 0300.

Pole (2, −5) obejmuje pełny kwadrat EPSG:2180 [781067,584959,783115,587007] z powiatami 2061 i 2002. Zachowujemy drogi za granicą PRG. Kotwica (782091,585983,155.29) z NMT 2025 w PL-EVRF2007-NH. Trasa QA biegnie na południe od Białostockiej (256316807) do 1527541345. Nie dodajemy punktu zlecenia. Wjazd i dopuszczenie HGV pozostają UNVERIFIED.

Orto GUGiK 2024 i przekrój w profile.png uzasadniają 7 m na 256317012 (WORKING_VALUE poza pomiarem). Krótka korekta jednej krawędzi pozostawiała kontakt z krawężnikiem. Ciągły przekrój usuwa go bez zmiany trasy. Węzły n4576285066 i n14130870258 dzieli 3,44 m. Promień powrotu krawężnika 3 m przy pierwszym (WORKING_VALUE) zachowuje oba wloty i usuwa sześć luk na jezdni. Nie jest to promień skrętu pojazdu. Pozostaje ostrzeżenie dla przejazdu bocznego 462223342 → 1553164315. Dachy używają miejskiej reguły roof_weathering.

Zapis produktów odizolowano pod artifacts/bialystok-dojlidy-solniczki/lab, ponieważ staging odmawia zapisu na C:, a derived wskazuje na main. Przed włączeniem do gry lider przenosi produkty po sprawdzeniu SHA i odbiera szew z Dojlidami Górnymi w obu kierunkach. Nie włączać połączenia bez kontroli zapór, poboczy, niwelety i pasów. [Pomiary i wyjątki](../../artifacts/bialystok-dojlidy-solniczki/WYNIKI.md).
