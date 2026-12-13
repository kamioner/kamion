183 regiony po wyłączeniach, 71 lokalnych ortofotomap
Następny krok → cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/research-regiony-s25/photos.py
OSM przycięte do 183 kafli, 15912 rekordów
Następny krok → cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/research-regiony-s25/photos.py 25
112 rastrów WMS GUGiK i 33 próbki geowyszukiwania Commons
Następny krok → cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/research-regiony-s25/audit.py
Kontrola ortofoto 179 profili regionalnych i 4 narożników, 5188 rekordów KartaView
Następny krok → cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/research-regiony-s25/pano.py
1728 unikatowych miniatur, źródła i selekcja przestrzenna
Następny krok → cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/research-regiony-s25/report.py
183 opisy kadrów i priorytet zdjęć wewnątrz kafla
Następny krok → cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/research-regiony-s25/report.py
183 karty i manifesty, 1528 lokalnych wpisów zdjęciowych, 37 kafli z parami brama–obiekt
Następny krok → cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
77 testów zielonych, 2745 plików sprawdzonych po SHA-256
Następny krok → cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/research-regiony-s25/local.py
Uzupełniono Commons i Mapillary, 99 pełnych kafli, 1702 zdjęcia lokalne
Następny krok → cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/research-regiony-s25/verify.py
183 mapy kontroli osi, bram, przejazdów i pozycji zdjęć, korekta opisu DK65
Następny krok → cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/research-regiony-s25/finish.py
Raport, galeria 183 regionów i weryfikacja 2745 wpisów
Następny krok → Start-Process artifacts/research-regiony-s25/galeria.html
Porządek końców plików po kontroli git diff
Następny krok → git status -sb
