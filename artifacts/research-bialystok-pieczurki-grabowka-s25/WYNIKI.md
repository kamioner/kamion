# Wyniki – Pieczurki / Grabówka, S25

Odbiór częściowy. [Pakiet](../../research/refs-bialystok-pieczurki-grabowka/README.md) powstał od zera. Zmienione pliki to README, STATUS, manifest.csv, osm.csv, drogi.csv, miasto.wkt, O01–O20.jpg oraz skrypty teren, pomiar, kadry, foto, plansze i manifest w katalogu pakietu. Bez zmian świata.

| Miara w pakiecie | Przed | Po |
|---|---:|---:|
| Rekordy wyciągu OSM | 0 | 2502 |
| Odcinki w tabeli drogowej | 0 | 261 |
| Zdjęcia naziemne | 0 | 14 z 30 |
| Okna ortofoto | 0 | 20 |
| Punkty kamer | 0 | 10 |
| Tereny ocenione / potwierdzone dla zestawu | 0 / 0 | 3 / 0 |

Zweryfikowano 34/34 sumy z manifestu. Kwerenda Commons dała 9 zdjęć w polu, Mapillary 3 z 40 w prostokącie geograficznym, Panoramax 2, KartaView 0 użytecznych. Wycinki ORTO nie zastępują brakujących 16 zdjęć. W pierwszej kolejności uzupełnić Ciołkowskiego, rondo i Białostocką. Nie doliczono zdjęć spoza granic ani niepewnie zlokalizowanych.

Dowody w tym katalogu obejmują [plan](plan.png) z żółtymi osiami wybranych dróg i czerwonymi obrysami, [wjazdy](bramy.png) z siatką co 5 m kolejno 764576064, 686846915 i 686846911 oraz [log](testy.txt). Tło © GUGiK 26.05.2024, nakładka © OpenStreetMap contributors ODbL 1.0. Lokalne pliki poza Git obejmują orto.jpg, photo.jpg, o0.jpg, o10.jpg i surowe JPEG w Data/raw/refs/refs-bialystok-pieczurki-grabowka. Atrybucje w manifeście w kolejności czytania plansz.

Testy na pierwszym planie, 77 zaliczonych w 102,63 s.

~~~powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~

Brak ADR 0373 w gałęzi. Miejskie osie nie przecinają pola w lokalnej kopii. Nie potwierdzono aktualności oznakowania, promieni, dostępu i relacji skrętu. Zakres badawczy wykluczał edycję regionu, generatora i budowę sceny. Import, przejazd, VQA High clear/overcast przed i po pozostają do odbioru lidera.

Lider powinien zacząć od sprawdzenia obwiedni skrętu z 81710303 w 806066937 oraz 986449121, zweryfikować bramę i wyjazd. Nie kierować ciężkiego zestawu na Wiśniową z maxweight=8. Nie zatwierdzać celu 686846911 bez odnalezienia wjazdu.
