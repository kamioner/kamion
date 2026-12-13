# Wyniki research-dw676-suprasl-01-s25

Pakiet [README](../../research/refs-dw676-suprasl-01/README.md) i [manifest](../../research/refs-dw676-suprasl-01/manifest.csv) na gałęzi zadania. Stan początkowy bez pakietu. Po badaniu 47 zdjęć w polu (30 Wysockiego z otoczeniem, 10 Białostocka, 4 Raginisa, 3 Krzywoustego), 6 ujęć WMS w tym jedno kontrolne poza polem, 105 rekordów osm.csv, 3 propozycje zleceń i 11 kamer w tym jedna poza polem. Liczba zatwierdzonych wjazdów dla zestawu 0 → 0.

## Dowody i zakres

- Dodano README.md, manifest.csv, osm.csv, dojazdy.csv, STATUS.md i kadry/*.jpg w research/refs-dw676-suprasl-01/ oraz niniejszy raport. Pliki źródłowe w lokalnym Data/raw/refs/refs-dw676-suprasl-01/ poza Git. Zweryfikowano 53 różne sumy SHA256, granice punktów i dekodowanie 47 miniatur do 800 px. Odrzucono jeden kadr Mapillary na południe od pola.
- PBF 261108, zapytania WMS i metadane w pakiecie. 3 relacje zakazów przy węźle, 8 przecięć zachodniego szwu. Początek way 513377576 leży 403,19 m na wschód od granicy. Nie przesuwać ronda do tego pola.
- W worktree wykonano przez wgpy.cmd polecenie "-m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py". Wynik 77 passed in 81.64s, lokalny tests.log obok raportu.
- Brak osobnego ADR 0383 w tej rewizji. Obowiązywała karta i zakres research. Bez generowania regionu, importu, przejazdu, VQA High clear/overcast i modyfikacji gry. Nie potwierdzono aktualności oznakowania, skrajni ani legalności przejazdu. Osi z lokalnego wycinka miejskiego brak w polu.
- Lider powinien sprawdzić pary jezdni na S/E z sąsiadem oraz obwiednię zestawu od Wysockiego przez 690716739 do bramy 6480782875. Odcinek 690716731 jest prywatny. Przed aktywacją zlecenia ustalić prawo wjazdu i powrót. Pomiar 28,9 m opisuje wyłącznie fragment osi dojazdu.
