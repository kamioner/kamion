Staging prywatny 15 plików, 614182637 B. ADR 0363.
Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis -k antoniuk
Odtworzono prywatny staging 15 plików 614182637 B
Dalej: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner odbior-bialystok-antoniuk-s25
Obejrzano 12 par orto i grafu z trasą, brak wpisów route_links
Dalej: Get-Content artifacts/odbior-bialystok-antoniuk-s25/seams.md
Szwy 4 granice 77 dróg 0 FAIL 2 UWAGA, błąd cp1250 po zapisie raportów
Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_city_budget_s25.py -k antoniuk
Test punktów referencyjnych i raport GIS przed odbiorem Win64
Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q -s artifacts/odbior-bialystok-antoniuk-s25/test_antoniuk.py
GIS i budżety 77 OK 2 skip, 24 punkty do 5 mm, city bez selekcji
Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/build_region.py --region bialystok-antoniuk --offline-index
build_region 1307 węzłów 1558 krawędzi, zachowano graf HEAD bez nowego maxspeed:backward na w166604066
Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/roads/build_world.py --region bialystok-antoniuk --context --refresh-restrictions
build_world Errno 28 na chunk_3_1.low.glb, usunięto 52 własne częściowe GLB, slot zwolniony
Dalej: Get-PSDrive C,D,E
Eksport trasy 1034 próbki 2067,72 m, 27 węzłów
Dalej: Get-PSDrive C,D,E
DO POPRAWY raport po Errno 28, brak Win64 i VQA, 1,19 GiB na C
Dalej: Get-PSDrive C,D,E
