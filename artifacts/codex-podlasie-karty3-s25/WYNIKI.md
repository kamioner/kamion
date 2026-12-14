# Podlasie — karty 81–160

Gałąź codex-podlasie-karty3-s25, karty w bc02e5484. Kolejka 80 → 160. Dodano 80 plików zadania/*/task.md, [indeks](zadania.md), [godła](arkusze.csv), [SIMC](miejscowosci.csv), [log](testy.log) i raport. Uzupełniono STATUS.md.

- 81–129 obejmują 13 miast powiatowych, 130–157 wszystkie 25 ośrodków z research/podlasie/miasteczka. Na 158–160 wybrano Piątnicę Poduchowną, Wiznę i Zawady w polach DK64.
- Z etap-2b.csv wzięto punkty ADMS_P. Przy zajętym centrum i dla kolejnych pól preferowano przyległe pola przecinające obszar miejscowości z dużą liczbą budynków wg plan.csv. Liczby dotyczą całego kafla. Karta 137 obejmuje skraj Goniądza, centrum jest w dw670-02.
- Sprawdzono 80 unikalnych ID, bbox, szwy, linki do 31 tabel i zgodność wykazu godeł. Zero kolizji z kartami 01–80, inwentarzem i nazwami katalogów Data/Regions.
- 197 wpisów, 139 różnych SIMC. Zachować początkowe zera. Powierzchnie z przecięć OT_ADMS_A GUGiK BDOT10k w EPSG:2180. Dostępne lokalnie 9 paczek powiatowych, wykaz wsi niepełny. Dla 32 pól powierzchnia ośrodka UNVERIFIED.
- 305 przypisań, 227 godeł siatki 1:5000 dla bbox bez bufora. Kontrola metody na 60/60 kartach 21–80 zgodna. Dostępność NMT, orto i roczniki do potwierdzenia w WFS.
- Drogi wg planu, © OpenStreetMap contributors, ODbL. Przejezdność i położenie typów zabudowy wymagają sprawdzenia na etapie wykonania.
- Cztery zestawy GIS przez wgpy.cmd, 77 zaliczonych w 153,52 s. Wyłącznie dokumentacja, bez budowy świata, Unity i wizualnego QA.

Lider może przejrzeć pierwszą kartę przez `Get-Content artifacts/codex-podlasie-karty3-s25/zadania/81*/task.md`, przydzielić ADR, wskazać wlot i przypiąć dane przed zleceniem.
