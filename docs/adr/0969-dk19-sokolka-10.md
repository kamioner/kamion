# ADR 0969 — DK19 Wasilków – Sokółka, odcinek 10

Pozostawiamy definition_only do odbioru. Po build_region zachowujemy pole i komendę offline z aktualizacją SHA region.yaml. Produkty świata są prywatne w artifacts/private w worktree. Obowiązują ADR 0166, 0203, 0209 i 0960.

Oś OSM 278995108 ma jedną krawędź 546,043 m. Usuwamy via z authored_override, bo przy dwóch węzłach eksportował 820 punktów i 1640 m mimo pozytywnego check-route. Bez via uzyskano 274 punkty i 546 m w każdym kierunku. Kamery kontrolne patrzą na szwy 09 i 11.

Przecięcia osi z PBF podlaskie-261108 w EPSG:2180 wynoszą (787211, 613241.9676905407) oraz (787594.1660637283, 613631). Odchylenie od końców sąsiadów w obu kierunkach wynosi 0 m. Wszystkie trzy piny NMT wskazują 2025. Zgodność wysokości sąsiednich siatek po zbudowaniu pozostaje UNVERIFIED.

OSM © OpenStreetMap contributors, ODbL 1.0. Na tej drodze brak tagów bridge, construction i zakazu hgv, brak relacji ograniczeń. maxaxleload 11,5 t, maxspeed:hgv 70 km/h, route_start zawiera ogólne 90 km/h. Do sprawdzenia przez lidera obsługa limitu HGV w playerze. Stan rzeczywisty robót i oznakowania UNVERIFIED.
