# Wyniki – research-bialystok-bema-s25

12.12.2026, gałąź research-bialystok-bema-s25. Pakiet badawczy gotowy. Dojazd HGV pozostaje UNVERIFIED. Bez push i scalania.

| W tym pakiecie | Przed | Po |
|---|---:|---:|
| Zdjęcia w manifeście | 0 | 55 |
| Osie główne objęte analizą | 0 | 7 |
| Ways / punkty OSM | 0 | 1764 / 782 |
| Pola ortofoto / nałożenia osi | 0 | 24 / 6 |
| Kamery | 0 | 8 |
| Przeanalizowane tereny / dopuszczone wjazdy | 0 / 0 | 3 / 0 |

## Pliki i dowody

- Git research/refs-bialystok-bema/ – README.md, manifest.csv, drogi.csv, punkty.csv, STATUS.md. Historia etapów 66d1dcd1c, 55da6ebc6, 392f17b6, cf69791f7 i commit raportu.
- Data/raw/refs/refs-bialystok-bema/ – lokalne JPEG, metadane, city.json i skrypty robocze. Obejrzano 58 zdjęć, odrzucono 2 wnętrza i powtórzenie pozycji. 55 odrębnych SHA-256 zgodnych z plikami w bbox, w tym 34 Mapillary i 21 Commons. Azymut 21 Commons nieznany. Materiał historyczny 2013–2023. Zasady licencyjne i źródła w README i manifeście.
- Obok raportu poza Git – foto.jpg, commons.jpg, orto.png, detal.png, porownanie.png, testy.txt. Obejrzano wszystkie plansze. GUGiK 27.05.2024, 4/4 SHA zgodne. OSM 08.11.2026. UM 105 obiektów pobranych z usługi wskazanej w lokalnym manifeście, licencja nieustalona.
- Testy z cwd worktree, przez wskazany wgpy.cmd, 77 passed in 147.56s. git diff --check bez błędów.

~~~powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~

## Decyzja dla lidera

Najpierw sprawdzić Składową 237039090 → 1308643958/59 → brama 12118894815 → plac 1308643960. Sprawdzić zgodę, szerokość, skrajnię i obwiednię zestawu w obu kierunkach. Nie dopuszczać dojazdów do 1192582191 i 1167321217 przez drogi lub bramy access=no. Przy Octowej sprawdzić parkowanie na skrajach przekroju, przy Hetmańskiej i Składowej zweryfikować zatoki. Promienie osi w README są szacunkami. Brak pełnego audytu relacji skrętów i znaków.

Zgodnie z zakresem research nie zmieniono regionu, generatora ani Unity. Nie wykonano ingest, build_world, --check-route, odbioru szwów, importu ani VQA High clear/overcast. Testy dotyczą istniejącego kodu. Brak pliku ADR 0365 w gałęzi. STATUS.md i artefakty w obrębie wskazanego worktree.
