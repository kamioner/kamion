# Podlasie 21–80 • codex-podlasie-prep2-s25

**60/60 gotowych do ingestu offline.** Numer karty pochodzi z katalogu codex-podlasie-karty2-s25/zadania. Bbox dobrano po id z plan.csv. Kolumna priorytet nie wyznacza numeru karty. Poniższa tabela rezerwuje ADR 0406–0465. Nie utworzono pustych ADR.

## Wynik i ograniczenia

- Seria 21–80 miała 0 wpisów Region i 0 indeksów offline. Teraz ma 60 wpisów, 60 indeksów, 120 manifestów rastrów i 60 sources.authored.json. Łącznie z etapem 1 rejestr obejmuje 80 kart. Plik coverage.csv w katalogu dowodów zawiera tylko etap 2.
- Na kafel sprawdzono 4 464 769 węzłów NMT 1 m PL-EVRF2007-NH (bbox + 32 m) i 67 108 864 piksele ortofoto RGB 2024 0,25 m (bbox). Każdy kafel ma zero braków. Oryginalny audit.log i coverage-before.csv pokazują stan przed uzupełnieniem 35. Końcowy wynik tej karty zawiera coverage35.csv.
- NMT 2025 z dwoma wyjątkami. Dla 76 przepisano cztery arkusze XYZ 2020 do ASC na tych samych całkowitych węzłach bez interpolacji. Na 35 zabrakło 225 615 węzłów w arkuszach 2025. Z [WCS GRID1 GUGiK](https://www.geoportal.gov.pl/pl/usluga/uslugi-pobierania-wcs/) dodano 225 147 węzłów EVRF i 468 wysokości z GRID1 KRON86 przeliczonych do EVRF na podstawie dwóch siatek geoid2011 [PROJ](https://cdn.proj.org/) (GUGiK, CC BY 4.0). Rok WCS UNVERIFIED. Na 44 685 wspólnych węzłach mediana bezwzględnej różnicy WCS EVRF i ASC wynosi 0 m, maksimum 0,92 m. Pierwszeństwo mają ASC 2025. Mediana odchylenia przeliczonego KRON względem ASC wynosi −0,0815 m. Zalecana kontrola szwu 35 i 76 przy budowie kart.
- PRG wykazał dodatkowe przecięcia względem planu dla 34 i 35 (1416) oraz 76 (1410 jako główny). Przygotowano BDOT10k GPKG i LoD1/LoD2 dla siedmiu powiatów. Źródła GUGiK, modele 3D CC BY 4.0, status przeglądu prawnego w manifestach. OSM © OpenStreetMap contributors, ODbL, Geofabrik 261108 Podlaskie. Nie potwierdzono kompletności OSM po stronie mazowieckiej.
- Cache 266 plików, 10 038 529 189 B z surowymi źródłami konwersji. SHA256.txt zweryfikowano na kopii dla lidera. Staging prywatny 60/60 oraz ponownie 35. Lokalne junctiony gugik, osm, derived odpięte wyłącznie w tym worktree, derived nieutworzony. Bez zapisu do wspólnych danych i generated.
- pytest.log obejmuje cztery zestawy budżetowe, rejestr i katalog regionów (266 passed, 2 skipped, testy zależne od produktów świata). Po dodaniu testu spójności manifestów registry.log zawiera 4 passed. Wyników nie sumować.
- Zmieniono tools/worldgen/regions.py, tests/gis/test_podlasie_registry.py, scripts/stage-podlasie.ps1, Data/Admin, Data/Plans/podlasie-s25, Data/Regions, Data/SourceManifests, docs/LICENSES.md i STATUS.md. Bez ingestu wynikowego, build_world, Unity, visual-qa i PNG. Nie badano przejezdności ani szwów w grze.

## Rezerwacja ADR i staging

| Karta | Kafel | ADR | Powiaty | NMT | Orto | Braki NMT / orto | Ingest |
|---|---|---|---|---:|---:|---|---|
| 21 | podlaskie-070-090 | 0406 | 2014 | 4 | 4 | 0 / 0 | gotowy |
| 22 | podlaskie-070-089 | 0407 | 2014 | 4 | 4 | 0 / 0 | gotowy |
| 23 | podlaskie-069-089 | 0408 | 2014 | 4 | 4 | 0 / 0 | gotowy |
| 24 | podlaskie-069-088 | 0409 | 2014 | 4 | 4 | 0 / 0 | gotowy |
| 25 | podlaskie-069-087 | 0410 | 2014 | 4 | 3 | 0 / 0 | gotowy |
| 26 | podlaskie-068-087 | 0411 | 2014 | 4 | 4 | 0 / 0 | gotowy |
| 27 | podlaskie-068-086 | 0412 | 2014 | 4 | 4 | 0 / 0 | gotowy |
| 28 | podlaskie-067-086 | 0413 | 2014 | 4 | 4 | 0 / 0 | gotowy |
| 29 | podlaskie-067-085 | 0414 | 2014 | 4 | 4 | 0 / 0 | gotowy |
| 30 | podlaskie-066-085 | 0415 | 2014 | 4 | 4 | 0 / 0 | gotowy |
| 31 | podlaskie-066-084 | 0416 | 2014 | 4 | 4 | 0 / 0 | gotowy |
| 32 | podlaskie-065-084 | 0417 | 2014 | 4 | 4 | 0 / 0 | gotowy |
| 33 | podlaskie-064-084 | 0418 | 2014 | 4 | 4 | 0 / 0 | gotowy |
| 34 | podlaskie-064-083 | 0419 | 2014 1416 | 4 | 4 | 0 / 0 | gotowy |
| 35 | podlaskie-064-082 | 0420 | 2014 1416 | 4 | 4 | 0 / 0 | gotowy |
| 36 | podlaskie-095-099 | 0421 | 2002 | 4 | 4 | 0 / 0 | gotowy |
| 37 | podlaskie-101-083 | 0422 | 2003 | 4 | 4 | 0 / 0 | gotowy |
| 38 | podlaskie-101-082 | 0423 | 2003 | 4 | 4 | 0 / 0 | gotowy |
| 39 | podlaskie-102-082 | 0424 | 2003 | 4 | 4 | 0 / 0 | gotowy |
| 40 | podlaskie-102-081 | 0425 | 2003 | 4 | 4 | 0 / 0 | gotowy |
| 41 | podlaskie-102-080 | 0426 | 2003 | 4 | 4 | 0 / 0 | gotowy |
| 42 | podlaskie-101-080 | 0427 | 2003 | 4 | 4 | 0 / 0 | gotowy |
| 43 | podlaskie-101-079 | 0428 | 2003 | 4 | 4 | 0 / 0 | gotowy |
| 44 | podlaskie-101-078 | 0429 | 2003 | 4 | 4 | 0 / 0 | gotowy |
| 45 | podlaskie-101-077 | 0430 | 2003 | 4 | 4 | 0 / 0 | gotowy |
| 46 | podlaskie-100-077 | 0431 | 2003 | 4 | 4 | 0 / 0 | gotowy |
| 47 | podlaskie-100-076 | 0432 | 2003 | 4 | 4 | 0 / 0 | gotowy |
| 48 | podlaskie-100-075 | 0433 | 2003 | 4 | 3 | 0 / 0 | gotowy |
| 49 | podlaskie-099-075 | 0434 | 2003 | 4 | 4 | 0 / 0 | gotowy |
| 50 | podlaskie-099-074 | 0435 | 2003 | 4 | 4 | 0 / 0 | gotowy |
| 51 | podlaskie-099-073 | 0436 | 2003 | 4 | 4 | 0 / 0 | gotowy |
| 52 | podlaskie-099-072 | 0437 | 2003 | 4 | 4 | 0 / 0 | gotowy |
| 53 | podlaskie-098-072 | 0438 | 2003 | 4 | 4 | 0 / 0 | gotowy |
| 54 | podlaskie-098-071 | 0439 | 2003 | 4 | 4 | 0 / 0 | gotowy |
| 55 | podlaskie-098-070 | 0440 | 2003 | 5 | 4 | 0 / 0 | gotowy |
| 56 | podlaskie-098-069 | 0441 | 2003 | 4 | 4 | 0 / 0 | gotowy |
| 57 | podlaskie-097-069 | 0442 | 2003 2010 | 5 | 3 | 0 / 0 | gotowy |
| 58 | podlaskie-097-068 | 0443 | 2003 2010 | 4 | 4 | 0 / 0 | gotowy |
| 59 | podlaskie-096-068 | 0444 | 2010 2003 | 4 | 3 | 0 / 0 | gotowy |
| 60 | podlaskie-096-067 | 0445 | 2010 | 4 | 4 | 0 / 0 | gotowy |
| 61 | podlaskie-095-067 | 0446 | 2010 | 4 | 4 | 0 / 0 | gotowy |
| 62 | podlaskie-095-066 | 0447 | 2010 | 4 | 4 | 0 / 0 | gotowy |
| 63 | podlaskie-094-066 | 0448 | 2010 | 4 | 4 | 0 / 0 | gotowy |
| 64 | podlaskie-094-065 | 0449 | 2010 | 4 | 4 | 0 / 0 | gotowy |
| 65 | podlaskie-093-065 | 0450 | 2010 | 4 | 4 | 0 / 0 | gotowy |
| 66 | podlaskie-093-064 | 0451 | 2010 | 4 | 4 | 0 / 0 | gotowy |
| 67 | podlaskie-093-063 | 0452 | 2010 | 4 | 4 | 0 / 0 | gotowy |
| 68 | podlaskie-093-062 | 0453 | 2010 | 3 | 3 | 0 / 0 | gotowy |
| 69 | podlaskie-092-062 | 0454 | 2010 | 2 | 2 | 0 / 0 | gotowy |
| 70 | podlaskie-092-061 | 0455 | 2010 | 4 | 4 | 0 / 0 | gotowy |
| 71 | podlaskie-092-060 | 0456 | 2010 | 4 | 4 | 0 / 0 | gotowy |
| 72 | podlaskie-093-060 | 0457 | 2010 | 4 | 4 | 0 / 0 | gotowy |
| 73 | podlaskie-093-059 | 0458 | 2010 | 4 | 4 | 0 / 0 | gotowy |
| 74 | podlaskie-093-058 | 0459 | 2010 | 4 | 4 | 0 / 0 | gotowy |
| 75 | podlaskie-093-057 | 0460 | 2010 | 4 | 4 | 0 / 0 | gotowy |
| 76 | podlaskie-093-056 | 0461 | 1410 2010 | 4 | 4 | 0 / 0 | gotowy |
| 77 | podlaskie-097-117 | 0462 | 2011 | 4 | 4 | 0 / 0 | gotowy |
| 78 | podlaskie-097-118 | 0463 | 2011 | 4 | 4 | 0 / 0 | gotowy |
| 79 | podlaskie-097-119 | 0464 | 2011 | 2 | 2 | 0 / 0 | gotowy |
| 80 | podlaskie-097-120 | 0465 | 2011 | 4 | 4 | 0 / 0 | gotowy |

## Następny krok lidera

Po integracji uruchomić w świeżym worktree danej karty. Podstawić id z tabeli. Opcja -DetachDerived odpina lokalne dowiązanie bez kasowania danych celu. Następnie wykonać ingest z --offline-index zgodnie z kartą.

~~~powershell
$tile = 'podlaskie-070-090'
pwsh scripts/stage-podlasie.ps1 -Region $tile -CacheRoot 'C:\Users\matma\Documents\Claude\kamion\artifacts\codex-podlasie-prep2-s25\cache' -DetachDerived
if ($LASTEXITCODE) { throw 'Błąd stagingu' }
~~~
