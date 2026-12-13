# Wyniki · research-dw676-suprasl-03-s25

[Pakiet i kamery](../../research/refs-dw676-suprasl-03/README.md) · [Manifest](../../research/refs-dw676-suprasl-03/manifest.csv) · [OSM](../../research/refs-dw676-suprasl-03/osm.csv) · [Testy](testy.txt)

Wynik researchu dla Karakul na gałęzi zadania. Priorytet DW676 zachód–północ. Żadnego wjazdu nie zatwierdzono dla zestawu ciężarowego.

| Miara w pakiecie | Przed | Po |
|---|---:|---:|
| Obejrzane zdjęcia z przypisaniem praw |0|30|
| Węzły / linie OSM |0|60 / 272|
| Porównania ortofoto z OSM |0|5|
| Punkty kamer |0|8|
| Propozycje lokalizacji / zatwierdzone |0 / 0|2 / 0|

Dodano README.md, manifest.csv, osm.csv, STATUS.md i F00–F29.jpg w research/refs-dw676-suprasl-03 oraz niniejszy raport, testy.txt i pięć PNG w katalogu raportu. 26 zdjęć CC0, 4 CC BY-SA 3.0. Wszystkie wpisy mają plik, autora i datę. Zdjęcia skupione w Karakulach. Panoramax zwrócił pustą listę, KartaView ograniczyło dostęp. Wasilkowska ma pokrycie z góry przy rondzie, bez samodzielnego kadru ulicznego.

Obejrzane dowody GUGiK 2024 i © OpenStreetMap contributors ODbL 1.0, szczegóły w README. Środki obrazów w EPSG:2180.

- [A0 rondo](A0.png) 783330/599082
- [A1 bramy](A1.png) 783450/598570
- [A2 sklep](A2.png) 784665/598582
- [A3 północ Karakul](A3.png) 784751/598930
- [A4 południe Karakul](A4.png) 784606/597902

Lokalne pliki robocze w Data/raw/refs/refs-dw676-suprasl-03. SHA256 odpowiedzi OSM t2 7B58BE6289B111517E0EB0521B2B9534D398D0DEFD30AA7C3E3003BB5E4C078B. SHA256 przeglądu WMS ort.jpg E92086D3C4B3BF5A6504DDA31175B7989FAD25D3D2077BB6464096D33E637156.

Przez wgpy.cmd wykonano `-m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`. 77 zaliczonych w 87,31 s. Testy dotyczą repozytorium i nie potwierdzają przejazdu.

Bez zmian generatora i regionu, budowy świata, Unity i VQA High clear/overcast. ADR 0385 niedostępny w gałęzi. Nie potwierdzono azymutów zdjęć, gatunków, znaków tonażowych, promienia manewru ani legalności przejazdu.

Lider powinien rozstrzygnąć kolejność powiatów 2002/2061, następnie zweryfikować krótki odcinek 672186803 i zebrę 13019359730 na nowszych kadrach. Pozostawić plac przy Kościelnej jako kontekst do pomiaru bram, sprawdzenia dostępu i symulacji obwiedni skrętu.
