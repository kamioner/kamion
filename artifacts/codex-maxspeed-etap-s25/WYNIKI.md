# Audyt prędkości D67 · etapy 1–6

Gałąź `codex-maxspeed-etap-s25`. Źródło pomiaru to lokalny `podlaskie-261108.osm.pbf`, migawka 8.11.2026 zgodna z SHA-256 manifestu. Dane © OpenStreetMap contributors, ODbL 1.0.

## Pokrycie i wynik zmiany

| Etap i oś | Długość osi (km) | OSM `maxspeed` | Metry bez `maxspeed` | Metry na domyślnych 50 km/h po zmianie |
|---|---:|---:|---:|---:|
| 1 DW669 | 7,514 | 100,00% | 0 | 0 |
| 1 S8 / DW671 | 17,288 | 77,77% | 3 842,75 | 3 842,75 |
| 2 DW678 | 23,453 | 81,96% | 4 230,50 | 4 230,50 |
| 3 DK65 | 34,665 | 99,54% | 161,14 | 0 |
| 4 DW676 | 11,159 | 95,74% | 475,74 | 475,74 |
| 5 DK8 | 27,103 | 100,00% | 0 | 0 |
| 6 DK65 / DW670 / DK8 | 47,803 | 25,36% | 35 678,21 | 35 624,65 |

Pokrycie ważono długością planowanych osi w EPSG:2180. Licznik obejmuje `maxspeed` bez sufiksu, a pomiar odróżnia tagi kierunkowe i grafowe wartości domyślne. Dopasowanie osi do PBF objęło 100% długości. Etap 1 odtworzono skierowanym grafem OSM przez punkty kontrolne DW669 i szwy S8/DW671. Etapy 2–6 używają polilinii z planów wraz z odcinkami dojazdowymi ujętymi w źródłach. Oś etapu 6 ponownie przebiega przez część osi etapu 3. W etapie 2 planistyczna oś początkowych 3,456 km biegnie przeciwnie do `oneway`. W etapie 6 analogicznie dotyczy to 194,43 m na DW670, ways 282801634 i 189261216. Pomiar opisuje wybrane osie w planach. Stan drugich jezdni i przejazdów po imporcie pozostaje **UNVERIFIED**.

## Braki i sprzeczności

- **Etap 1, S8 / DW671.** Wszystkie 15 ways głównej jezdni S8 na badanej osi ma 120 km/h, na 9,506 km. Pierwsza luka od km 9,506 do 13,150 obejmuje łącznice węzła Jeżewo i początek DW671, w tym 2,729 km way 97647194. Na Sokołowskiej od km 14,001 do 14,200 dwa ways mają wyłącznie kierunkowe 70/90 km/h. Graf odczytuje 50 km/h. W węźle i na DW671 brak podstaw do przyjęcia wspólnej wartości dla całej luki.
- **Etap 2, DW678.** Braki między km 3,378–3,456 (w sąsiedztwie wartości 70 i 100), 9,649–13,556 (ciąg pięciu ways przed odcinkiem z `source:maxspeed=PL:urban`) i 23,208–23,453 (końcówka osi na way 172251744). Na Lipowej znak `city_limit` w węźle 12184867233, km 14,594, wskazuje D-42 w kierunku powrotnym. Po przekroczeniu tej granicy way 1316507807 nadal niesie 90 km/h z `source:maxspeed=PL:rural` przez około 30 m do początku odcinka 50. To rozjazd granic w migawce. Położenie i obowiązujący limit wymagają potwierdzenia.
- **Etap 3, DK65.** Cztery mosty bez tagu, wszystkie pomiędzy połączonymi odcinkami tej samej DK65 z 90 km/h. Wprowadzono fallback opisany poniżej.
- **Etap 4, DW676.** Pięć ways (310,51 m) ma tylko limity kierunkowe. W stronę Supraśla obowiązuje wg tagów 90 km/h na km 5,185–5,349 i 70 km/h na km 6,456–6,602. W drugą stronę wartości są odwrotne. Kartoteka pokazuje też 165,23 m bez limitu kierunkowego ani ogólnego. Krótkie luki wypadają m.in. między 70 i 50 km/h oraz przy zmianie przekroju.
- **Etap 6, DK65 / DW670 / DK8.** Na samych ways z ref 670 brakuje `maxspeed` na 33,923 km w 32 ways. W pobliżu Goniądza istnieje krótki odcinek 50 km/h ze źródłem `PL:urban`, dalej 60 km/h i długi ciąg bez tagów od km 17,177 do 45,537. Na dojeździe DK65 w Mońkach brakuje także 1,702 km przed pierwszym odcinkiem 90. Dwa mosty DK65 pokrywają się z etapem 3. Granic zabudowy i limitów od Goniądza do DK8 nie można wiarygodnie wyprowadzić z numeru DW670.

## Graf i oznakowanie

- `roadgraph.edge_attrs` bez `maxspeed` daje 50 km/h w całym zasięgu. Ta wartość trafia m.in. do eksportu trasy i binarnego grafu GPS. Graf nie rozstrzyga strefy zabudowy ani limitów kierunkowych, warunkowych czy ciężarowych. W lokalnym OSM występuje m.in. 120 ogólne / 80 dla HGV na S8 oraz 90 ogólne / 70 dla HGV na części DW678. Liczby w tabeli dotyczą limitu ogólnego.
- `built_up.Zone` stosuje odrębne reguły oznakowania wg ADR 0279. W braku wartości OSM wybiera 20 w `living_street`, 50 w obszarze zabudowanym, 90 na zwykłej DK/DW poza nim i 100 przy rozpoznanym przekroju dwujezdniowym. Jezdnię S8 zapisaną jako `highway=motorway` potraktowałby bez tagu jak autostradę (140 km/h), ponieważ fallback nie rozróżnia S8 od autostrady. Dla tej osi S8 w D67 pokrycie tagiem głównej jezdni wynosi 100%. Łącznice mają odrębny kontekst.
- `signs_route` odczytuje B-33 z liczby na węźle OSM i D-42/D-43 z kodu znaku lub `city_limit`. Reguły wyznaczają także przybliżone D-42/D-43 z zabudowy BDOT10k i landuse, a w Białymstoku korzystają z roboczego obrysu całego miasta. E-17a/E-18a opisują miejscowość, a początek i koniec limitu obszarowego wyznaczają D-42/D-43. Generator może użyć `city_name` jako wskazówki położenia granicy. W pasie 25 m od osi migawka zawiera 0 B-33, 1 `city_limit` i 0 mapowanych E-17a/E-18a. Fizyczne oznakowanie pozostaje **UNVERIFIED**.
- `furniture.speed_signs` dotychczas generował B-33 z wartości różnej od 50 na kwalifikujących się łańcuchach, także dla wartości ustawowej wpisanej w OSM. Reguła może dać znak bez potwierdzenia w terenie, np. 120 na S8, oraz pominąć B-33 50 bez osobnego węzła. Nowy fallback mostowy jest wyłączony z tej reguły i zachowuje pochodzenie w grafie.

## Authored override

| Most OSM | Etap 3, km od początku osi | Kafel | Graf przed → po |
|---|---:|---|---:|
| 272699573 | 3,171–3,189 | dk65-grajewo-03 | 50 → 90 km/h |
| 407798961 | 4,514–4,550 | dk65-grajewo-04 | 50 → 90 km/h |
| 58806560 (Biebrza) | 11,350–11,432 | dk65-grajewo-09 | 50 → 90 km/h |
| 440562862 | 12,254–12,279 | dk65-grajewo-09 | 50 → 90 km/h |

`Data/Overrides/maxspeed.authored.json` zapisuje 90 km/h jako **WORKING_VALUE** dla krótkich, dwukierunkowych mostów na DK65. Podstawą są ten sam przekrój, ciągłość z sąsiednimi 90 km/h oraz brak mapowanego znaku w promieniu 300 m (**WORKING_VALUE**, zasięg kontroli). Najbliższe mapowane poligony residential leżą 21,93 m i 120,71 m od dwóch mostów. Żaden nie przecina osi mostu. O przypisaniu decyduje ciągłość z sąsiednimi odcinkami 90 km/h. Zweryfikować granice przy aktualizacji migawki. Jawny limit ogólny albo wczytywany tag kierunkowy, warunkowy lub strefowy blokuje fallback. Graf zachowuje niską pewność, a GPS traktuje źródło jako inne niż OSM. Pokrycie samego OSM pozostaje 73,73% ważone po osiach. Zmiana obejmuje 161,14 m unikalnych mostów, w tym 53,55 m liczonych ponownie na osi etapu 6.

## Dowody i integracja

- Testy GIS przez wgpy.cmd dały 63/63 testy budżetowe przed zmianą i 111/111 testów po zmianie, w tym 63 budżetowe. Po wzmocnieniu asercji B-33 ponowny test regresji dał 11/11. Logi są w budzety-przed.txt, testy-po.txt i test-regresji.txt.

- `pokrycie.csv` zawiera podsumowanie przed i po. `odcinki.csv` zawiera way ID, kilometraż, tagi i obie wartości grafu dla całych osi. `znaki.csv` zawiera położenie, kierunek i dane źródłowe znaku. `dk65-kontekst.csv` wiąże cztery mosty z sąsiadami i kontrolą otoczenia. `dk65-przed-po.png` przedstawia statyczny podgląd GIS.
- Zmiany produkcyjne obejmują `Data/Overrides/maxspeed.authored.json`, `tools/worldgen/{build_region,osm_extract,roadgraph}.py` i `tools/worldgen/streetscape/{built_up,furniture}.py`. Test regresji to `tests/gis/test_stage_maxspeed.py`. Pomiar odtwarza `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-maxspeed-etap-s25/audyt.py`.
- **Poza wykonaniem w tej gałęzi** zostały Unity, `build_world`, regeneracja współdzielonych danych, odbiór znaków w terenie i visual QA High clear/overcast. Wynik CPU/GPU na nowych kaflach pozostaje **UNVERIFIED**.
- **Następny krok lidera po integracji.** W zaplanowanej fali odbudować `dk65-grajewo-03`, `dk65-grajewo-04` i `dk65-grajewo-09`. Pierwszy krok z katalogu integracyjnego to `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/build_region.py --region dk65-grajewo-03`. Dalej odtworzyć eksporty tras i grafu GPS w kolejności fali. Po zajęciu slotu wykonać import i High clear/overcast oraz sprawdzić PNG, ze szczególną kontrolą DW678 na Lipowej i nieoznaczonych granic DW670.
