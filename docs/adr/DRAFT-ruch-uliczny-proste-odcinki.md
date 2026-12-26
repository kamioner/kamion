# ADR (szkic): ruch uliczny na odcinkach bez skrzyżowań

Status: propozycja działu `swiat`, 26.12.2026. Numer nadaje producent. Podstawa: D103, punkt 10 w `docs/PLAN.md`.

## Decyzja
1. Symulacja (`RoadTrafficSim`) działa w metrach EPSG:2180, bez Unity i bez fizyki. Scena (`RoadTraffic`) tylko przelicza pozycję bieżącym początkiem układu, więc szwy kafli i przesunięcia nie wymagają obsługi.
2. Odcinki powstają w grze z grafów `*_route.bytes` tym samym planerem co GPS. Nie ma osobnego pliku torów, który mógłby się rozjechać z mapą.
3. Auto pojawia się i znika tylko poza widokiem. Auto w kierunku gracza rusza tylko wtedy, gdy zdąży odjechać poza widok przed końcem odcinka.
4. Auta są kinematyczne. Tuż przed zetknięciem z zestawem przechodzą na zwykłą fizykę.
5. Modele pochodzą z aut zaparkowanych w załadowanych kaflach. Kafel bez takich aut nie dodaje modeli.

## Dlaczego nie istniejące klasy `Traffic*`
`TrafficPool`, `TrafficBody` i `TrafficColumn` sterują ciałami fizycznymi w układzie jednej sceny i są związane z placem testowym. Zostają bez zmian na etap skrzyżowań.

## Skutki
- Bez rond wyprzedzanie jest rzadkie, a auta w tę samą stronę są mało widoczne.
- Wysokość jezdni szukana jest krokami wzdłuż drogi od zestawu, bo promień z góry trafiłby w wiadukt nad DW678.
- Szerokość pasa 3,5 m jest stałą w danych, bo KRTG nie zawiera szerokości. Sprawdzona na siatkach kafli w 16 przekrojach DW678.

## Dowód
`dotnet test tools/traffic-runner/Tests`. Zachowanie w Unity: UNVERIFIED.
