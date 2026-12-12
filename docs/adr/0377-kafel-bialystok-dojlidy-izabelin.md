# 0377 — Białystok Dojlidy / Izabelin

Status roboczy. Kafel 17, pole (1,-4). Przyjmujemy cały prostokąt EPSG:2180 [779019,587007,781067,589055] z obu powiatów 2061 i 2002. Kotwica (780043,588031,147.21) opiera się na NMT 2025 PL-EVRF2007-NH. Granica miasta nie przycina dróg.

Kontrola przebiega Mickiewicza od północy do wschodu po 977514050 i 977514049. Obie krawędzie asfaltowe są dwukierunkowe w grafie i mają wspólny węzeł 9045029617. Osobny ciąg Olmonty–Olmoncka sprawdzamy jako połączenie grafu. Brak podstaw do dodania działki, wymuszenia skrętu lub dopuszczenia tranzytu ciężarówek. Nie zmieniamy ręcznie geometrii. Punkty i okna QA są jawne w route_endpoints.json i junction_checks.authored.json.

Do integracji wymagane są sprawdzenie niwelety z obu GLB, kontrola oznakowania i przejazdy Win64. Pomiary oraz ograniczenia zawiera artifacts/bialystok-dojlidy-izabelin/WYNIKI.md.
