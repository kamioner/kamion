# ADR 1069 — DK19 Wasilków – Sokółka, odcinek 6

## Decyzja

Zachowujemy przejazd istniejącą DK19 między szwami planu d67-etap9. Nie włączamy budowy S19 do trasy. Odbiór playera pozostaje otwarty. Stan robót odnosi się do podlaskie-261108.osm.pbf. Orto z 2024 r. nie potwierdza późniejszych zmian.

## Dane i pomiary

Przed pracą istniała definicja bez świata. Po ingest i build_region --offline-index graf ma 29 węzłów i 25 krawędzi, a warstwa zabudowy 61 budynków. SHA zgodne dla 12/12 plików. Cztery arkusze NMT mają ten sam rocznik 2025 zgodny z sources.authored.json. Brak styków różnych roczników wewnątrz kafla. NMT 133,38–153,86 m PL-EVRF2007-NH, kotwica (784139, 608511) na 146,67 m. Brakujące próbki NMT i piksele orto po 0.

| Szew | Węzeł EPSG:2180 | Odchylenie od planu | Z w m |
|---|---|---:|---:|
| 05/06 | 783360.276, 607487 | 0,000254 m | 144,38 |
| 06/07 | 784623.662, 609535 | 0,000270 m | 147,10 |

Trzy odcinki źródłowe DK19 pokrywają oba szwy, 2406,344 m w PBF. W grafie 8 węzłów i 2406,343 m w każdą stronę. Brak hgv=no i relacji zakazów dotykających DK19, maxaxleload=11.5. Eksport trasy ma 1204 punkty. Sąsiednie grafy i zgodność wysokości z nimi pozostają UNVERIFIED.

## Kontrola po imporcie

W wycinku OSM jest 16 odcinków budowy. Wiadukty w budowie na layer=1 przecinają oś w (783402.893, 607555.180) i (784391.135, 609156.362). Strumień w przepuście na layer=-1 przecina ją w (783577.020, 607835.193). Sprawdzić skrajnię i odwodnienie. Na porównaniach planu z orto widać drogi boczne, nie można potwierdzić geometrii wiaduktów. Raport spójności wskazuje dwa lane_blind_end poza trasą przy n146969088 na relacjach między drogami 34171694 i 229264421. Sprawdzić krawężniki przy skręcie. Brak ścian terenu powyżej 0,15 m.

Dowody w artifacts/tile-dk19-sokolka-06-s25. Testy GIS dały 75 zaliczonych i 2 pominięte. Po uzgodnieniu importu Win64 wykonać visual-qa High clear i overcast, obejrzeć PNG i przejechać 05–06–07 w obu kierunkach.
