# Fala 107 · codex-game-triage107-s25

Po S101 i rezerwacjach do B-8215 zaproponowano S102, przeprowadzkę archiwum na Podlasiu. Backlog 1d127df453, karty 12a9ca6b05.
Od 0 do 15 rezerwacji i 15 wpisów w queue.txt dla tej fali, każdy dokładnie raz. Sprawdzono odczyt 15 task.md z env.md, nagłówkiem gry i kartą w artifacts/codex-g107-b8301-s25 do codex-g107-b8315-s25.
Zmiany obejmują STATUS.md, docs/owner/BACKLOG-S102.md, zadania/*.md, sciezki.txt i ten raport. Kopia dowodów w artifacts/codex-game-triage107-s25.
Kolejność fabularna i kolejka — B-8301–8305 pakowanie i załadunek, B-8306–8309 rampa i trasa, B-8310–8313 przekazanie i zwroty, B-8314–8315 koszty i doba.
Wszystkie mogą ruszyć równolegle. Każda ma własne wejścia i czyta CargoFit.cs, identyczny w HEAD planisty i main 14346a14700b104dae79c912a85dc32af29481ff. S102 nie musi być scalony do startu.
Porównano listy kart z wykazem 60 unikalnych ścieżek. Brak trafień w drzewie tego SHA i nazw modeli lub testów w dostępnych zadania/*.md, task.md i sciezki.txt innych zleceń (rg do głębokości 3).
Wyłącznie dokumentacja i zlecenia. Bez następnego planisty, osobnego odbioru, Unity, build_world, visual-qa i testów GIS. Implementacje i testy UNVERIFIED.
Lider po integracji sprawdza na badanym SHA model, test i obie .meta według sciezki.txt. W odbiorze D107 zestawić klasy B8301Tests–B8315Tests i oczekiwane liczby przypadków z raportów z XML. Zaliczać wyłącznie komplet Passed, braki przekazać dalej.
