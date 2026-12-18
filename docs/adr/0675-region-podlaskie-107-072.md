# 0675 — Podlaskie 107-072, karta 289

Status częściowy. GIS i świat lokalny gotowe do kontroli par. Odbiór playera oczekuje.

## Decyzja

Zachować przebieg way 60105327 między S (791851.873, 537855) i W (791307, 538870.036) w EPSG:2180. Kontrola obu kierunków daje po cztery węzły. Limit OSM maxaxleload=8 t wymaga potwierdzenia nacisków zestawu. Brak relacji zakazu skrętu w ekstrakcie. Oznakowanie, roboty i legalność przejazdu UNVERIFIED.

## Dane i konsekwencje

Siatka (7, -28), powiaty 2005 i 2003. NMT 2025 PL-EVRF2007-NH, kotwica (792331, 538879, 164.09). Piny S i W zgodne rocznikowo. Brak grafów sąsiadów w tej rewizji. Porównać wysokości i przekroje z 107-071 i 106-072 przed odbiorem.

Mediany offsetu w qa_report wynoszą −2,56, −3,50 i −3,75 m, odległości do BDOT10k odpowiednio 0,33, 0,05 i 0,25 m. Wymagana kontrola krawędzi i poboczy. Brak podstaw do jednolitej korekty. Bez ręcznej typizacji zagród.

Dla przypiętego bbox OSM warstwa landuse jest pusta. Do odtworzenia użyć prywatnego offline.py z dowodów zadania przed ścieżką build_region.py lub build_world.py. Dodaje kolumny pustej ramki w osm_extract.load_layers. Lider powinien obsłużyć ten przypadek we wspólnym generatorze.
