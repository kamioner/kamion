# Podlasie — karty 161–260

Gałąź codex-podlasie-karty4-s25, commit kart 75a980202. Kolejka wzrosła ze 160 do 260 różnych ID. Dodano 100 plików zadania/*/task.md, [indeks](zadania.md), [godła](arkusze.csv), [miejscowości](miejscowosci.csv), [log testów](testy.log) i raport. Uzupełniono STATUS.md.

| Etap wg plan.csv | Wolne przed | Karty | Wolne po |
|---|---:|---|---:|
| 1 S/DK | 353 | 161–228 | 285 |
| 2 ośrodki i strefy | 60 | 229–260 | 28 |

Wykluczono ID kart 01–160 i katalogów Data/Regions. Spośród pól z lokalnymi paczkami wszystkich powiatów wymienionych w planie wybrano wszystkie 32 pola etapu 2 oraz pierwsze 68 etapu 1 według priorytetu. Etap oznacza klasyfikację pola w planie, także gdy wcześniejsza seria przypisała mu inną rolę. Ośrodek odniesienia może leżeć poza polem. Szwy uwzględniają istniejące regiony i wcześniejsze numery kart. Dla podlaskie-076-128 zachód i północ leżą poza planem.

- 437 przecięć, 243 różne SIMC. Zachować zera wiodące. Powierzchnie OT_ADMS_A z BDOT10k GUGiK po przecięciu z bbox w EPSG:2180, zaokrąglone do pełnych m². Użyto Data/raw/gugik i kopii z artifacts/codex-podlasie-prep2-s25/cache dla 2003 i 2010. Przy granicy województwa wykaz obejmuje tylko powiaty planu.
- 369 przypisań do 225 godeł. Przecięcie obrysu pola bez bufora z siatką 1:5000 po transformacji do EPSG:4326. Metoda zgodna z 80/80 kartami 81–160. Roczniki i dostępność NMT oraz orto wymagają potwierdzenia w WFS.
- Drogi i budynki wg artifacts/codex-podlasie-plan-s25/plan.csv. © OpenStreetMap contributors, ODbL. Przejezdność i lokalne typy budynków do sprawdzenia podczas realizacji.
- Sprawdzono numerację, unikalność, bbox, szwy, odnośniki do typologii, indeks i zgodność wykazów z kartami. Cztery zestawy GIS przez wgpy.cmd, 77 zaliczonych w 341,30 s.
- Wyłącznie dokumentacja. Pominięto domknięcie D104. Bez budowy świata, Unity i wizualnego QA.

Lider może otworzyć [kartę 161](zadania/161-tile-podlaskie-103-098-s25/task.md), przydzielić ADR, wskazać wlot DK65 i przypiąć dane źródłowe.
