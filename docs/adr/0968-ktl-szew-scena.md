# ADR 0968 — Szew KTL etapu 3 ze sceną etapu 1–2

19.12.2026, zlecenie `codex-ktl-q4-05-s25`. Luka D104 / ADR 0546: brak pomiaru szwu wysokości, drogi i pokrycia na granicy kafla KTL ze sceną. `knyszyn-w` zajmuje komórkę `podlaskie-091-108` (scena, nie kafel etapu 3). Zachodni sąsiad etapu 3 to `podlaskie-090-108`. Próbka par etap 1–2: `podlaskie-056-111` | `podlaskie-057-111`.

## Pomiar przed poprawką

Na obu wspólnych krawędziach surowy NMT 1 m ma max |Δ| = 0,0 m (2049 próbek). Heightmap sceny zgadza się z NMT poniżej 0,3 mm. Siatka `terrain_conformed` sceny na cięciu drogi odchodzi od NMT o 0,515 m (`knyszyn-w`) i 0,620 m (`057-111`); odpowiednio 22 i 21 próbek przekracza 5 cm WORKING_VALUE. Osie jezdne sceny spotykają OSM w planie z Δ = 0. Graf OSM bez filtra dokłada track/path/footway. Pokrycie `knyszyn-w` vs BDOT 2008 na szwie: 0/257 rozjazdów. BDOT powiatu 2006 nie leży w lokalnym `Data/raw/gugik`.

## Decyzja

Eksporter KTL2 (`tools/worldgen/ktl/export_batch.py`, generator 2) na styku ze sceną:

1. Wspólna krawędź wysokości dostaje próbki `terrain_conformed` sceny. Różnica względem surowego NMT wygasa liniowo przez 16 m w głąb kafla KTL (WORKING_VALUE). Próg odbioru na krawędzi: ≤ 5 cm WORKING_VALUE.
2. Graf zapisuje wyłącznie klasy `roadgraph.DRIVABLE` i tnie oś do bbox kafla. Bufor 8 m z generatora 1 odpada, żeby wstęga KTL nie wchodziła w scenę i nie dublowała jezdni.
3. Pokrycie zostaje z BDOT10k powiatu kafla, clipping `parcels.pack_parcels` do bbox. Brak pakietu BDOT blokuje eksport; nie uzupełnia się pokrycia z OSM.
4. Brak całego arkusza NMT blokuje eksport kafla. IDW z ADR 0960 dotyczy luk ≤ 0,5% węzłów, nie brakującej ćwiartki.

Wynik zapisu tylko do wskazanego `--out` (domyślnie `artifacts/`). Bez `Data/raw/derived` i `Data/Regions/*/generated`.

## Poza zakresem

Streaming, sceny gry, runtime Unity czytnika KTL2, masowy eksport Podlasia. `podlaskie-091-108` nie jest kaflem etapu 3.
