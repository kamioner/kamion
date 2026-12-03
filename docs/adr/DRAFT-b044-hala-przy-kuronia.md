# B-044 — Cokół, attyka i południowy łącznik hali przy Kuronia

Status: propozycja do odbioru po eksporcie Dojlid. Źródła projektu to recenzje s19-0179, s20-0185 i s20-0196 oraz ADR 0185 i 0242.

Na P11-094 obróbka jest cienka i zbliżona tonem do ściany. Recenzja 0185 P2-1 wskazała czarny obrys jako wadę renderu. W obu LOD-ach zastosowano lico o wysokości 0,12 m i liniowym albedo o 10% niższym od panelu (WORKING_VALUE). Lico korzysta z istniejącego `hall_wall_smooth` i próbkuje środkową część panelu. Odsłonięte naroża tworzą styk okładziny. Wyłączono losowane zewnętrzne rynny i rury oraz kratki wentylacyjne głównej hali. P11-094 nie pokazuje ich rzędów. Zakres odwodnienia poza kadrem ma status UNVERIFIED.

ADR 0185 odczytał 281 px okładziny i 294 px całej ściany przy narożniku NE. Różnica odpowiada w przybliżeniu 0,8 m po odniesieniu do wysokości z LoD1. Przyjęto poziomy wierzch cokołu 153,45 m nad datum EVRF2007 (WORKING_VALUE). Próbki NMT 1 m na środkowych 90% ściany północnej dają 0,56–0,92 m widocznego cokołu. UV pionowo układa dokładnie 16 pełnych pasów między cokołem a obróbką. Nad cokołem moduł geometryczny wynosi 1,088 m na pas, a częstotliwość tekstury pozostaje 1,15 m w przestrzeni UV. Nominalna wysokość LoD1 głównej hali wynosi nadal 18,92 m.

Pomiar GUGiK NMPT 0,5 m dał 3 878 próbek po odsunięciu granicy projektowanego łącznika o 0,8 m od brzegu. Rzędne p5 / mediana / p95 wynoszą 164,90 / 165,08 / 167,04 m; cieńsze wysokie pasma i urządzenia zwiększają górny percentyl. `rosti-south-link` ma strop High na 165,08 m i wierzch attyki na 165,38 m. Obrys rozcięto wyłącznie w rejonie łącznika. `keep_point_en` zachowuje identyfikator BDOT10k na północnej bryle z obydwiema bramami. Oddzielony południowo-zachodni fragment zachowuje rzędną LoD1 i dziedziczy ustawienia elewacji gospodarza. Dokładna granica południowego szwu i data nalotu to UNVERIFIED.

Odtworzenie pomiaru: `tools/worldgen/qa/dsm_roof_levels.py --region bialystok-dojlidy --bbox-en 500 125 755 395`. Wycinek NMPT o SHA-256 `be80d8a5a8119c52974c142f0e574633c93d8c69fc3a3006334da20a50708eea`. Źródło danych: Główny Urząd Geodezji i Kartografii. [Geoportal – NMPT](https://www.geoportal.gov.pl/pl/dane/numeryczny-model-pokrycia-terenu-nmpt/)

P11-094 jest referencją fotograficzną (Rakoon, 2023-09-03, CC0). [P11-094 w Wikimedia Commons](https://commons.wikimedia.org/wiki/File:20230903_135016_September_2023_in_Bia%C5%82ystok.jpg)
