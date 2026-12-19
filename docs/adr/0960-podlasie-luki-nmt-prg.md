# 0960 — Podlasie, luki NMT i granica kraju

Decyzja lidera z 19.12.2026. Dotyczy przygotowania źródeł S25 (siatka ADR 0203, wyjątki ADR 0209).

1. Najpierw sprawdzamy publiczny skorowidz GUGiK GRID1 PL-EVRF2007-NH i uzupełniamy brakujące arkusze. Ważne pomiary mają pierwszeństwo. Błąd usługi nie dowodzi braku danych.
2. A — dla pojedynczych luk i małych skupisk w Polsce do 0,5% węzłów rdzenia włącznie stosujemy IDW z ważnych pomiarów w promieniu 32 m na siatce z marginesem 32 m. Bez wysokości kotwicy. Zapisujemy maskę napraw, liczność i SHA w manifeście. Brak sąsiadów zatrzymuje zatwierdzenie.
3. B — o zasięgu Polski decyduje geometria PRG A00, nie obrys dostawy BDOT ani uproszczone granice powiatów. Zapisujemy maskę kraju w manifeście. Za granicą kontynuujemy teren od polskiej krawędzi z wygładzeniem i tłumieniem reliefu. Usuwamy drogi i budynki poza Polską z wyjątkiem OSM do 200 m. Wewnątrz Polski nadal obowiązuje A.
4. Do coverage.csv trafiają wyłącznie kafle po kontroli pokrycia. Wyjątki nie uchylają wymogu pokrycia orto. Przed zleceniem stagingu wymagamy zgodności manifestów i CheckOnly z cache prep6.
