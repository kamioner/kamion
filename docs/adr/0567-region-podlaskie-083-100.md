# 0567 • Targonie-Wity i DK64

16.12.2026 • GIS gotowy, odbiór Win64 oczekuje. Kontynuacja ADR 0166 i 0203.

## Decyzja

Karta 181, siatka (-17, 0). Przyjmujemy przejazd kontrolny DK64 z S do W.
Oba kierunki mają po 9 węzłów. Limit OSM 10 t na oś wymaga sprawdzenia zestawu.
Zachodnie skrzyżowanie n1900453488 wypada 8,892 m od granicy po osi.
Sprawdzić je po połączeniu kafli. KRTG zachowuje trzy składowe grafu.

Zostawiamy przypięte NMT 2025 i orto 2024 z prep4 oraz obrysy generatora.
Na orto skupisko zagród jest przy drodze lokalnej na północ od DK64.
Dla obrysów BDOT10k bliżej niż 100 m od osi ways 345311181, 1332594555 i 1332594557
mediana minimalnej odległości od osi wynosi 16,04 m dla 30 domów
i 51,22 m dla 84 budynków gospodarczych. Bez dodatkowych wzorców zagród.

## Konsekwencje i odtworzenie

Na S i W zgodne XY i wysokości terenu. Szerokość z BDOT10k 6 m, na szwach
generator raportuje 7 m. Porównać obie jezdnie w streamingu. Poza trasą
lane_blind_end przy n1130336225 do inspekcji. E i N wymagają sąsiadów.
Odtworzyć ze stagingu scripts/stage-podlasie.ps1 z -DetachDerived przez wgpy.cmd,
build_region.py --offline-index oraz pod heavy build_world.py --context
--refresh-restrictions i scripts/export-route.py z --region podlaskie-083-100.
Dowody w artifacts/tile-podlaskie-083-100-s25/WYNIKI.md.
