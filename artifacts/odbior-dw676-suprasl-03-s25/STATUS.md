GIS przed 87/90. Uzgodniono TERYT 03 z rejestrem i SHA. 1 passed, 10 deselected in 1.65s
Dalej: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner odbior-dw676-suprasl-03-s25
Odtworzono NMT 2049² (SHA zgodny), eksport 386 pkt. Pierwszy build zatrzymany na braku PRG w kopii.
Dalej: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner odbior-dw676-suprasl-03-s25
Build i eksport w kopii. route dw676-suprasl-03: 386 points, 771 m -> Data\Regions\dw676-suprasl-03\route_start.json
Dalej: pwsh artifacts/odbior-dw676-suprasl-03-s25/tmp/scripts/import-region.ps1 -Region dw676-suprasl-03 -BuildTarget Win64 (pod slotem heavy)
Po merge main 87/88, błąd TERYT 02. Import Win64 OK, 64 chunki. Błędna nazwa sceny w poprzednim VQA.
Dalej pod heavy: pwsh artifacts/odbior-dw676-suprasl-03-s25/tmp/scripts/visual-qa.ps1 -Scene World_dw676-suprasl-03_High -BuildTarget Win64 -Tier High -Pc
Szwy offline W 7/7, N porównano start 04. Brak aktywnych linków.
Dalej pod heavy: pwsh artifacts/odbior-dw676-suprasl-03-s25/kamery.ps1
VQA High Win64 12+12 OK, obejrzano planszę i rondo. Heavy zwolniony.
Dalej: git diff --stat main...HEAD
DO POPRAWY. Raport i dowody zapisane. Po integracji ponowić kontrolę szwów.
Dalej: cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_d67_etap4.py tests/gis/test_route_links_paths.py
