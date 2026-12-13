# Piaski — DO POPRAWY

Import Win64 zatrzymał się przed zapisem sceny. [Błąd Unity](import-error.txt) wskazuje jedną kolizję rzędów barier Henryka Sienkiewicza i Legionowej po ResolveClosures, odstęp 0,00 m. Slot heavy zwolniony. Brak podstaw do odbioru wizualnego i przejazdu.

![Wyloty w grafie](wezel.svg)

## Blokada importu

Na północnym szwie z Sienkiewicza węzeł n2181755361 ma stopień 3 i leży 5,603 m od granicy. Wyloty w207923556 i w207923561 mierzą 5,624 i 9,933 m. WorldEdgeBuilder.ReadExits kończy przejście na rozgałęzieniu. Liczy minimum z wartości authored i 80% długości. Daje to odpowiednio 4,499 i 7,946 m także przy najmniejszym dozwolonym setback_m równym 8 m. Lokalny world_edge.authored.json nie przesunie tych barier. Nie wprowadzono fikcyjnej korekty grafu.

Lider powinien przekazać właścicielowi WorldEdgeBuilder przypadek dwóch krótkich ramion przy granicy. Sprawdzić docinanie rzędów i colliderów testem dla tego węzła, zachowując zamknięcie obu dróg. Po poprawce ponowić import z -BuildTarget Win64 -MaterialTier High pod heavy.

## Pomiary przed i po

- [Audyt przed](audit.log) i [po scaleniu](after.log) dają 83/83 zgodne punkty, max |ΔZ| 0 m w zapisanych węzłach. S Krywlany 8, W Bema 23, N Sienkiewicza 21, E Mickiewicza 31. To pomiar grafu. Profile między punktami, fizyka i przejazd UNVERIFIED.
- route_links 0 → 0. Dla codex-bialystok-integ2-s25 do sprawdzenia wpisy menu i katalogu oraz połączenia Krywlany → Piaski → Bema. Start EPSG:2180 (777926,881 m E, 591103 m N), koniec (776971 m E, 592270,414 m N). Dla N i E zweryfikować kierunki osobno według ADR 0366.
- [Budżety](tests.log) 77/77. Brak osobnego testu pytest wskazującego literalnie ten region. [Staging i odbudowa](region.log) z 15 plików przez --offline-index. 1226 węzłów, 1382 krawędzie, 1483 budynki bez zmian. [Eksport](export.log) zachował 2196,08 m, 1099 punktów i 25 węzłów.
- [build_world --context](world.log) odtworzył brakujące produkty i KRTG w 4525,5 s. [Kontrola dróg](road_consistency_qa.json) wykryła 92 przypadki, na trasie 5 arrow_no_exit i 3 lane_blind_end. Zweryfikować m.in. strzałkę przy lokalnym EN (−494,79 m, −211,60 m) i koniec pasa (−483,40 m, −218,45 m). [Progi terenu](terrain_walls_qa.json) powyżej 0,15 m wystąpiły 18 razy, maks. 0,349 m. Wymagają kontroli w scenie.

## Referencje

![Zdjęcia kontrolne z pakietu Piasków](refs.jpg)

Zweryfikowano SHA-256 56 zdjęć. Dla ronda F140 (30,0 m) i F13 (31,5 m) sprawdzić wyspę, zieleń i zabudowę w tle, dla łącznika F480 (47,5 m) wysepki i szpalery drzew. Azymuty UNVERIFIED. Najbliższe zdjęcia dla Kopernika i południa 11 Listopada dzieli od kamer 370,9 i 493,9 m. Nie traktować ich jako zgodnych kadrów. Po udanym imporcie wyrenderować WorldC_High w High clear i overcast, obejrzeć PNG, zapisać pary i powtórzyć po poprawkach. Obecnie brak renderów przed i po.

Commity odbioru obejmują dowody w tym katalogu. Produkty generatora, manifest far-field, plik nawigacji i nowe .meta pozostały lokalnie poza commitem. Nie zmieniano wspólnych plików integracji.
