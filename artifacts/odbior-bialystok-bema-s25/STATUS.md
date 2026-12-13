Budżety przed odbiorem 76 OK, 1 FAIL (mediana 1,38 m, 57640 próbek). ADR 0365 sprawdzony.
Dalej: & 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd' -B -m pytest -q tests/gis
GIS 192 OK, 2 FAIL. Trasa 29 węzłów. Szwy W/S 14+24 dróg, N/E brak grafów.
Dalej: & 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd' -B scripts/export-route.py --region bialystok-bema
NMT 4/4 zgodne, R16 SHA zgodna. Eksport prywatny 1182 punkty, zgodny z repo.
Dalej: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner odbior-bialystok-bema-s25
Pierwsza budowa 64 pary GLB, wyjątek przy far_field (brak Data/Admin w kopii). Uzupełniono wejścia.
Dalej: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner odbior-bialystok-bema-s25
Po merge main budżety 77/77. Pełny GIS przerwany po zmianach w industrial-c, przywrócono te pliki. Testy miasta w city.log. Dalej: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner odbior-bialystok-bema-s25
Szwy 85 dróg, 0 FAIL, 0 UWAGA. Błąd kodowania konsoli po zapisie JSON i MD. Dalej: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner odbior-bialystok-bema-s25
Obejrzano 3 pary OSM / GLB High z pierwszego eksportu. Kolejka heavy. Dalej po przydziale w scratch: & 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd' -B tools/worldgen/roads/build_world.py --region bialystok-bema
build_world done 4201,8 s, 64 pary, eksport 1182 pkt JSON równy. 84 uwagi, 10 na trasie. Dalej: pwsh artifacts/odbior-bialystok-bema-s25/scratch/scripts/cab-lod0.ps1
DO POPRAWY. Brak miejsca na C:, 245 brakujących materiałów High. Dalej: Get-PSDrive C
