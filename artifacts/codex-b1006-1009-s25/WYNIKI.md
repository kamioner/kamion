# B-1006 i B-1009

Skrypt scripts/export-bialystok-seams.py sprawdza wersję planu przed odczytem kafli oraz skończoność i ścisłą kolejność granic obu osi przed tworzeniem par. Błąd granic zawiera ID. Testy w tests/gis/test_bialystok_full.py sprawdzają też brak otwarcia CSV. Uzupełniono STATUS.md i niniejszy raport.

Przed zmianą w module miejskim 1 test przeszedł, 11 nie przeszło. Po zmianie przeszło 11 z 12 oraz 77 z 77 testów budżetowych (budget_0221, typology_0238, world_v31, hero_bridge). Porównanie z 226005a5e na wspólnych danych potwierdziło identyczne 49/49 wierszy wraz z kolejnością.

Jedyna wcześniejsza rozbieżność pozostała w test_city_membership_and_seams. W wierszu danych 25 dla bialystok-dojlidy-gorne S bialystok-dojlidy-solniczki zapisany CSV wymienia oba grafy jako brakujące, obie wersje skryptu tylko pierwszy. git merge main dwukrotnie zwrócił Already up to date. Bez zmian CSV, Unity i visual-qa (wyłącznie walidacja offline, brak zmian wizualnych).

Dowody w C:\Users\matma\Documents\Claude\kamion\artifacts\codex-b1006-1009-s25\ — przed.log, po.log, porownanie.txt.
Lider po integracji codex-szwy-bialystok-s25 powinien sprawdzić odświeżony CSV poniższym poleceniem.

    cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_bialystok_full.py
