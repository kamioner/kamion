# 0367 — Kafel Białystok Pieczurki

Status proponowany do odbioru offline. Pole (2, −1) obejmuje cały kwadrat EPSG:2180 od (781067, 593151) do (783115, 595199). Pozostawiamy drogi po obu stronach granicy administracyjnej. Kotwica (782091, 594175, 141,18 m) korzysta z NMT 2025 w PL-EVRF2007-NH.

## Przebieg i granice decyzji

Trasa testowa biegnie ze wschodu przez Ciołkowskiego, Sulika, Komunalną i 42 Pułku Piechoty na zachód. Wybór łączy oba szwy, sprawdza zmianę klasy drogi i prowadzi przy obszarze 236098696 bez zakładania dostępu do prywatnego placu. Graf kierunkowy dopuszcza przebieg. Spośród 13 relacji ograniczeń KRTG nie odwzorował jednej. Przejazd zestawu i zgodność ze znakami pozostają UNVERIFIED.

Na Matejki stosujemy lokalne cofnięcie zapory o 8 m (WORKING_VALUE, world_edge.authored.json). Test geometrii redukuje liczbę podejrzanych par z 3 do 2 i usuwa jedyny przypadek NOT CUT. Dwie pozostałe wymagają potwierdzenia po ResolveClosures w playerze.

## Kandydat na zlecenie

Porównanie granic OSM z grafem i ORTO 2024 wskazuje kontakt Komunalnej z obszarem 236098696. Minimalne odległości osi grafu od granic 236098700 i 759184241 wynoszą odpowiednio 0 i 2,44 m. Granica użytkowania terenu nie wyznacza bramy. Brakuje potwierdzonych szerokości wjazdów, promieni, ograniczeń i obwiedni skrętu zestawu. Wszystkie trzy place pozostają UNVERIFIED, bez aktywnego zlecenia. Przed aktywacją sprawdzić oznakowanie, przeprowadzić próbę wjazdu i wyjazdu oraz użyć fikcyjnej nazwy.

Dowody w artifacts/bialystok-pieczurki obejmują place-candidates.json, ortofoto z grafem, route-graph.json, pomiary szwów i budgets.csv. Integrację z sąsiadami i decyzję o udostępnieniu trasy podejmuje lider.

Po kontroli GIS włączono roof_weathering w facade_rules zgodnie z regułą miejską z Bojar. Dla 2207 sklasyfikowanych budynków stosujemy progi city_dense z test_city_budget_s25.py (3 600 000 High i 1 550 000 Low).
