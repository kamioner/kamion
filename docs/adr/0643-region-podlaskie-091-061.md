# ADR 0643 — Czartajew, podlaskie-091-061

2026-12-16 • decyzja GIS do integracji, odbiór Win64 oczekuje.

Zgodnie z ADR 0166 i 0203 przyjmujemy pole (−9, −39), EPSG:2180 [758539,515327,760587,517375], kotwicę (759563,516351). Pin NMT 2025 PL-EVRF2007-NH, orto 2024, BDOT10k 2010 (kod powiatu), LoD1 2024 i LoD2 2017. OSM Geofabrik podlaskie-261108 © OpenStreetMap contributors ODbL. Indeks offline GUGiK i 12 SHA zweryfikowane.

Wybieramy DW690 N→E po 31582179 i 311317150. Oba kierunki przeszły kontrolę grafu. Brak tagów budowy, jednokierunkowości i zakazu HGV na tych ways oraz relacji zakazu w eksporcie. Stan w terenie UNVERIFIED. Bez ręcznej zmiany geometrii. Wymagany kontekst sąsiadów.

- N (759462.793,517375) DW690 oraz (759777.324,517375) way 214900929. Na drugiej drodze lane_blind_end poza trasą przy lokalnym (211.56,1024.05). Powtórzyć z 091-062.
- E (760587,516444.027) DW690. Z 092-061 różnica osi i z 0 m, sieć 7 m po obu stronach. Brak potwierdzenia szerokości z ostatniego buildu sąsiada.
- S z 091-060 bez przecięć. W (758539,515662.567) way 214906917 do weryfikacji z 090-061.

Orto pokazuje dwa wjazdy service 1454158070 przy północnej hali. Obrys BDOT pokrywa część dachu. Nie przypisujemy wzorca ani wymiarów z typologii. Sprawdzić plac i prześwit bram przed dopuszczeniem dostaw. Znaki obszaru zabudowanego są estymacją z OT_PTZB_A. Dowody i odtworzenie w artifacts/tile-podlaskie-091-061-s25/WYNIKI.md.
