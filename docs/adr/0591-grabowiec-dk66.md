# ADR 0591 — Grabowiec, DK66, podlaskie-097-078

Karta 205, plan 82. GIS gotowy do integracji warunkowej. Odbiór szwów i playera oczekuje.

## Decyzja

Zgodnie z ADR 0203 i 0166 zachowujemy pole (-3, -22) o bbox EPSG:2180 [770827,550143,772875,552191]. Kotwica (771851,551167,141.83 m PL-EVRF2007-NH) z NMT 2025. Dane GUGiK powiatu 2003, orto RGB 2024 i OSM Geofabrik podlaskie-261108 © OpenStreetMap contributors ODbL. Indeks offline prep4. Bez poprawek osi i ręcznych zmian zabudowy.

Trasa W (770827,550939.295) → E (772875,550619.042), odpowiednio way 221221765 i 1239762096. Graf w obie strony 2072,9 m. S i N bez przecięć grafu. OSM podaje maxaxleload 10 t, brak oznaczeń budowy, hgv=no i relacji zakazu na trasie. Dopuszczalność konkretnego zestawu i stan aktualny UNVERIFIED. Kontrola 12 węzłów, eksport 1037 punktów. Cztery kamery top_road w lokalnym EN na wysokości oka 1,6 m WORKING_VALUE.

## Konsekwencje

Przy odbiorze z 098-078 sprawdzić lane_blind_end na E=1024,18 m, poza trasą kontrolną. Z 096-078 sprawdzić próbkę pasa na E=-1024,291 m poza zasięgiem własnej siatki. Bez aktywnych sąsiadów nie zamykać odbioru. Estymacja route_s0148 przekracza 2 mln High. Potrzebny pomiar playera. Dowody i odtworzenie w artifacts/tile-podlaskie-097-078-s25/WYNIKI.md.
