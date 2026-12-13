# DW676 Supraśl 01 — DO POPRAWY

12.12.2026 · odbior-dw676-suprasl-01-s25 · ADR 0383

**Nie zatwierdzać przejazdu.** W tej gałęzi 01 występuje tylko w route_links.bialystok-candidates.csv. W route_links.yaml i runtime route_links.json nie ma połączeń 01. Obowiązuje no_standalone_start. Na renderach pojedynczej sceny stoją zapory. Przejazd zestawu, kolizje na styku i streaming w playerze Win64 pozostają UNVERIFIED.

## Wynik pomiarów

| Kontrola | Przed | Po |
|---|---|---|
| R16 | brak produktu 01 w derived | 8 396 802 B z 4 arkuszy NMT, [SHA zgodne z terrain.json](nmt.txt) |
| Świat | brak lokalnych GLB 01 | [64 fragmenty](build.log), High 530 MiB, Low 227 MiB |
| [Eksport trasy](export.log) | wersja w repo | 39 punktów, 78 m, bez różnicy w treści |
| [Import Win64](import.log) | brak lokalnej sceny | OK, High 220,1 MB, Low 99,0 MB według importera |
| Kontrola spójności dróg | 8 lane_blind_end i 1 obstacle_in_lane | [8 i 1](road_consistency_qa.json) |
| VQA edytora PC High | brak lokalnych ujęć | [clear 54](clear.log) i [overcast 54](overcast.log) |

Prywatna kopia robocza w artifacts zadania, generator przez wgpy.cmd, build_world i Unity pod heavy. Współdzielone derived i generated oryginalnego regionu bez zapisu. Generator zmienił manifest far-field przez junction do SourceManifests, zmianę cofnięto. Brak zdjęcia do opcjonalnej warstwy asphalt_detail_photo. To jeden stan wizualny bez zmian authored. Nie wykonano drugiej serii po poprawkach ani pomiaru FPS.

[Test rejestru i trasy 01](region.txt) przeszedł. [Etap 4 i cztery zestawy budżetowe](tests.txt) dały 85 PASS, 3 FAIL. W 02 i 03 różni się kolejność powiatów 2061 i 2002. W test_typology_0238.py mediana 1,38 m odbiega od BASE_M 1,50 m o 0,12 m przy wymaganiu poniżej 0,10 m. Pozostałe trzy zestawy budżetowe bez błędów. Wyniki sprzed generacji. Bez zmian testów i danych sąsiadów.

## Raginisa i przystanek

Od góry zdjęcie, clear, overcast. Zdjęcia z 28.06.2020, picturehoover, Mapillary, [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/), pomniejszone i zestawione z renderami. Kamera dw676-do-wygody ma azymut 230°, zdjęcia 178° i 177°. Porównanie dotyczy układu ulicy, kadry nie pokrywają się dokładnie.

[Źródło M33](https://www.mapillary.com/app/?pKey=482328629652133) — na zdjęciu zatoka z kostki i ciemna wiata po prawej pod drzewami. W grze najbliższa wiata stoi po lewej przy rozdziale jezdni. Po prawej widoczny jest wąski pas kostki i skarpa.

![M33 i dwa rendery powrotu](M33.jpg)

[Źródło M34](https://www.mapillary.com/app/?pKey=1442554316091793) — na dojeździe dwa pasy i linia przerywana zgadzają się. Na zdjęciu więcej drzew i czerwone wygrodzenie po prawej. Aktualność wygrodzenia UNVERIFIED.

![M34 i dwa rendery powrotu](M34.jpg)

W instances_7_7.json występują bus_shelter_black (1000,296 / −984,814) i bus_shelter_5m (946,341 / −1014,449), lokalne E/N w metrach. Zweryfikować przypisanie obu do jezdni, zatokę i węzeł OSM 6044556329 z załadowaną Wygodą przed przesuwaniem obiektów.

## Szwy i kolejność prac

1. **codex-bialystok-integ2-s25** — zweryfikować katalog, skład buildu i menu połączonej trasy bez osobnego startu 01. Włączyć Wygoda N ↔ 01 S oraz 01 E ↔ 02 W w route_links i odtworzyć zasób runtime. Osobno sprawdzić połączenie Wasilków 01 E ↔ 01 W. Pliki wspólne pozostawiono bez zmian.
2. [Porównanie grafów](seams.txt) według osm_way i najbliższego końca granicznego, © OpenStreetMap contributors (ODbL). S 18/18 i E 12/12 zgodne XY, Z terenu w węzłach oraz liczba pasów. W 1/1 zgodne XY i pasy, Z sąsiada null. To nie jest pomiar siatek kolizji. Przejechać w obu kierunkach przez S i E, sprawdzić dojazd do ronda w 02 oraz zachodni styk Nadawki.
3. **Powrót do Wygody** — way 249686131, pas 0, s=0,5 m, lokalnie 946,69 / −1023,83. Próbka 0,17 m od S ma what=none. Sprawdzić ciągłość asfaltu i kolizji, brak rozpoznanej powierzchni nie rozstrzyga o fizycznej przeszkodzie. Poza trasą sprawdzić osiem zakończeń pasów i [odsłonięcie 0,164 m](terrain_walls_qa.json) przy j:n2716922266.
4. Po korektach powtórzyć High w obu pogodach i testy. Do VQA użyć sceny World_dw676-suprasl-01_High. Pełne PNG w clear/ i overcast/ w katalogu dowodów poza Git. Poniżej przegląd obejrzanych ujęć.

![High clear](clear.jpg)
![High overcast](overcast.jpg)
