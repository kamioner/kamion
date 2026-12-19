# ADR 0962 — Cienie i osadzenie drzew w laboratorium KTL

19.12.2026, zlecenie `codex-ktl-q4-06-s25`. Luka D104 / ADR 0546 po rundzie jakości 3: na High brak cienia korony i cienia kontaktowego, pień impostora czyta się jako unoszący się nad murawą.

## Decyzja

Laboratorium KTL (`tools/tilelab/quality`) na High rysuje cień krzyża impostora (`Lab/VegetationShadow`, alpha clip 0,38) i odbiera cień na gruncie. Widoczny impostor zostaje billboardem bez rzucania cienia z kamery. Tarcza AO ma bok 0,64 m WORKING_VALUE i nie mnoży się przez wysokość drzewa.

Pień siada na NMT wizualnym kafla minus 0,12 m WORKING_VALUE. Billboard i caster są przedłużone o 0,25 m WORKING_VALUE w grunt, korona zostaje na dotychczasowej wysokości. ContactStrip i kontakt kół bez zmian. Format KTL1/KTLR bez zmian, więc wersja generatora nie rośnie i kafle nie są eksportowane ponownie.

Cień kierunkowy: dystans 180 m, 2 kaskady, siła 0,82 przy pogodzie clear i 0,34 przy overcast. Wszystkie te liczby są WORKING_VALUE laboratorium built-in, nie pomiaru gracza URP.

## Pomiar knyszyn-w

`detail.ktl` 1 940 119 B, SHA256 `ba695506e2936302048a7ff149915997f3f1e8cd751c2fb4124fb859d0e8d27a`. High 1920×1080, GPU `NVIDIA GeForce GTX 1070`. Przed: `load_ms=217.256`, `max_slice_ms=1.522`. Po: `load_ms=232.221`, `max_slice_ms=1.700`. 12 345 instancji, pominięte 0. GIS budżetowe: 77 passed.

Na `dk65_polna` brzoza `tree_birchyoung_0` E 446,04 N 519,60 ma zapisane Z 127,270 m i po snapie Y 127,153 m. Przed zmianą pień kończył się nad murawą. Po przedłużeniu pień styka się z gruntem na clear i overcast. Cień korony leży na poboczu i jezdni. Overcast daje miękki cień, bez czarnej plamy.
