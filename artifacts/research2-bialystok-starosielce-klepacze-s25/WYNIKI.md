# Klepacze · runda 2

**Częściowo wykonane.** Manifest 30 → 33 rekordy. Orto 30 → 30. Zdjęcia uliczne wewnątrz kafla 0 → 0 z 30. Kontekst poza polem 0 → 3, w tym jeden historyczny widok uliczny i dwa widoki tej samej posesji z góry.

W [pakiecie](../../research/refs-bialystok-starosielce-klepacze/README.md#runda-2) zmieniono README.md, manifest.csv i STATUS.md, dodano K01.jpg, K02.jpg i K03.jpg. Dowody to obejrzane miniatury, strony autorów i zdjęć wskazane w manifeście oraz zakres zapytań w README. Po przeliczeniu GPS kamery leżą odpowiednio 794,12 m, 282,19 m i 311,89 m za wschodnią granicą. Mapillary, Panoramax, KartaView, Flickr CC i Openverse nie dostarczyły potwierdzonych ujęć osi ani bram wewnątrz pola.

Kontrola CSV potwierdziła 33 unikalne ID, po 12 kolumn, zgodność pierwszych 30 rekordów z bazą oraz obecność trzech JPG. git diff --check bez uwag. Przez wgpy.cmd uruchomiono test_budget_0221.py, test_typology_0238.py, test_world_v31.py i test_hero_bridge.py z tests/gis. Wynik 77 passed in 73.25s.

Zakres wyłącznie badawczy. Brak zmian generatora i regionu, bez buildu, importu Unity i VQA. Nie potwierdzono znaków, prześwitów ani toru skrętu. Lider powinien pozyskać aktualne ujęcia z kamer O09, O11, O12, O18 i obu wlotów O30 zgodnie z README przed decyzją o przejeździe i dostawach. Zachować status kontekstowy.
