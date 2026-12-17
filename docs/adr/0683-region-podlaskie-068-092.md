# ADR 0683 — podlaskie-068-092, karta 297

## Decyzja

Dla połączenia 10 przyjmujemy trasę kontrolną DK63 z południa na północ po siedmiu krawędziach way 287220535. Oba kierunki przechodzą kontrolę grafu. Droga serwisowa 1377161708 ma access=no i nie należy do trasy. Nie dodajemy zabudowy ani bram na podstawie samych granic ADMS_A.

## Dane i odtworzenie

Siatka ADR 0203 (-32, -8), potok ADR 0166. Zachować sources.authored.json, NMT 2025 PL-EVRF2007-NH, orto 2024 i indeks offline. Na prywatnych danych po stage-podlasie uruchomić przez wgpy.cmd build_region.py --region podlaskie-068-092 --offline-index, następnie w slocie heavy roads/build_world.py --region podlaskie-068-092 --context --refresh-restrictions i scripts/export-route.py --region podlaskie-068-092. Pliki generatorów regionu i świata są w tools/worldgen.

## Konsekwencje

Nie przycinamy ręcznie końca pasa. Ostatnia próbka eksportu leży 0,566 m za granicą N. Wymaga kontroli z 068-093. Przed odbiorem sprawdzić również wjazd z 068-091, oznakowanie i wysepki w trzech kadrach junction_checks.authored.json. Odbiór Win64 pozostaje otwarty. Pomiary w artifacts/tile-podlaskie-068-092-s25/WYNIKI.md.
