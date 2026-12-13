# Wyniki badań • Białystok Dojlidy Stoczni

Gałąź research-bialystok-dojlidy-stoczni-s25, stan analiz 9fcf01611. Pakiet [README](../../research/refs-bialystok-dojlidy-stoczni/README.md), manifest.csv, graf.csv, szwy.csv, STATUS.md oraz niniejszy raport. Bez zmian generatora i regionu.

|Miara w nowym pakiecie|Przed|Po|
|---|---:|---:|
|Zdjęcia uliczne i lokalne|0|37|
|Okna ortofoto|0|3|
|Rekordy OSM|0|965|
|Przecięcia highway z bbox|0|36|
|Kamery kontrolne|0|8|
|Kandydaci do zleceń opisani w pakiecie|0|3|
|Potwierdzone wjazdy zestawu|0|0|

Wynik częściowy. 36 zdjęć Mapillary wzdłuż Zabłudowskiej, w tym węzeł Stoczni, oraz 1 Commons. Brak zdjęć wzdłuż samej Stoczni. 40 różnych plików, zweryfikowane SHA256 i pozycje w bbox. Atrybucje w manifeście. JPG poza Git w Data/raw/refs/refs-bialystok-dojlidy-stoczni/. Arkusze 6.png, 12.png, 18.png, 24.png, 30.png, 36.png odpowiadają kolejnym szóstkom M01–36, od lewej do prawej. Powiększenie s31.png. Orto wjazd.png, grid.png, zag.png i gmin.png. Dowody lokalne w katalogu raportu.

Testy w tym worktree przez wgpy.cmd -m pytest -p no:cacheprovider --basetemp=artifacts/research-bialystok-dojlidy-stoczni-s25/testtmp -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py. 77 passed w 99,51 s, testy.log. Brak pomiaru bazowego wydajności sceny.

Lider powinien najpierw ustalić treść wyjątku na M31 i potwierdzić aktualną organizację ruchu. Następnie sprawdzić wjazd 280926068 od SE na plac 197347294, zmierzyć promień i obwiednię zestawu. Wstrzymać aktywację zlecenia. Brak pokrycia miejskich osi, ADR 0371 i odczytu gatunków. Ingest, build, Unity oraz VQA High clear/overcast przed i po pozostają poza zakresem badań. Bez push i scalania.
