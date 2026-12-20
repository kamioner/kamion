# ADR 0981 — DK65 Mońki – Grajewo 01

Zbudowano lokalnie z indeksu offline. Odbiór Win64 oczekuje. Z definicji bez produktów powstał graf 78 węzłów i 75 krawędzi, 236 budynków oraz trasa 142 punkty. Kotwica EPSG:2180 (749323, 622847), wysokość z null na 170,81 m PL-EVRF2007-NH. Brak sources.authored.json, użyto czterech arkuszy NMT 2025 z wave-offline. SHA-256 zgodne dla 12/12 plików. Braki NMT i orto po budowie odpowiednio 0 próbek i 0 pikseli.

Trzy arkusze z 27 maja, D-c-1-1 z 2 lipca. W rdzeniu brak nakładania ważnych próbek. Na granicach arkuszy po 2156 par sąsiednich węzłów w każdej osi. Bezwzględne różnice wysokości R16 co 1 m mają p95 0,209 m N i 0,210 m E, maksimum 0,700 i 0,559 m. Pomiar obejmuje naturalne nachylenie.

Zakres nagłówka PBF podlaskie-261108 obejmuje bbox. Oś OSM 98072434 przecina szew Moniek (750347, 623683.951) i szew 02 (750134.206, 623871) zgodnie z planem po zaokrągleniu do 1 mm. Dwie krawędzie 283,317 m łącznie. --check-route przeszedł w obu kierunkach przez 3 węzły na tym kaflu. Brak tagów hgv, bridge i construction na way, 0 relacji zakazów skrętu. Istniejący Data/Overrides/osm_tag_fixes.yaml usuwa w KRTG maxaxleload=10 ze źródła z 2017 r. Faktyczne znaki i roboty UNVERIFIED.

Build z --context --refresh-restrictions. Trzy lane_blind_end poza trasą, 14 węzłów poza główną składową, zero ścian terenu powyżej 0,15 m. Cztery wskazane zestawy pytest dały 75 zaliczonych i 2 pominięte.

Lider po uzgodnieniu importu Win64 powinien sprawdzić przejazd przez komplet trzech kafli, oznakowanie oraz kamery dk65-monki i dk65-grajewo w High clear i overcast. Brak bazy przed, importu, renderów i oceny PNG.
