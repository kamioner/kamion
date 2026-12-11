# Kafel 16 — Krywlany i Olmonty, ADR 0376

## Wynik częściowy

Przed pracą w Data/Regions/bialystok-krywlany-olmonty był tylko pin NMT 2025. Dodano route_endpoints.json, junction_checks.authored.json, control_cameras_place.authored.json i puste overrides.yaml. Poza nimi zmiany obejmują ADR, STATUS i ten katalog. Brak odbioru offline.

CheckOnly potwierdził 15 plików (601 339 221 B). Zgodność SHA czterech arkuszy NMT i czterech ORTO sprawdzona dodatkowo w inspect_inputs.py. Sumy i tagi w inputs.txt. Źródła GUGiK i © OpenStreetMap contributors (ODbL).

- Bbox EPSG:2180 [776971, 587007, 779019, 589055]. NMT 2049², 0 zamaskowanych próbek, 136,40–161,50 m, [777995,588031] 145,66 m. ORTO RGB 8192², jeden piksel RGB 0,0,0. Dla podglądu przyjęto PL-1992 z manifestu, bo pierwszy TIFF nie zwrócił kodu EPSG i bezpośrednia mozaika zgłosiła CRS mismatch. Sprawdzić wynik build_region.
- Obejrzano ortho-osm.png. Żółte osie priorytetowe, pozostałe drogi i ścieżki turkusowe. Wiosenna biegnie na północy w lesie, dalej przez skraj zabudowy. Widoczne otwarte pola na południu. Ciągłość terenu lotniska przez granicę wymaga kontroli z Krywlanami. To porównanie OSM z ORTO 2024, bez GLB.
- Punkty z junction_checks zgadzają się z PBF do 0,01 m. N Krywlany i W dw678-01 mają katalogi derived, E Dojlidy-Izabelin brak podczas kontroli, S poza planem. Wszystkie szwy UNVERIFIED.
- Kandydat N–E przez Wiosenną, Ordynacką, Nadrzeczną i Olmonty. Graf pomocniczy tertiary uwzględnia jednokierunkowość, bez relacji zakazów. 1615,77 m między węzłami wewnętrznymi, bez odcinków do krawędzi. Wjazd, promień skrętu, działka, ograniczenia i legalność dla ciężarówki UNVERIFIED.
- Cztery bazowe zestawy budżetowe 77 passed w 120,32 s (budget.txt). Wyniki po generacji niedostępne.

## Blokada i przekazanie

Fizyczne repozytorium wskazane przez git rev-parse --show-toplevel leży na C:. stage-tile.ps1 wyklucza C: i D: dla zapisu (staging-guard.txt). Data/raw/derived prowadzi do main. Nie odpinano junctionów ani nie zapisywano produktów. Ogólny zakaz zapisu derived i generated wymaga potwierdzenia wyjątku dla prywatnego kafla.

Lider powinien zapewnić fizyczny worktree na E: z tymi commitami i potwierdzić prywatny zakres zapisu. Następnie staging bez -CheckOnly i blok Worker z codex-bialystok-prep-s25. Oczekują wave_inputs, build_region, check-route, build_world i eksport pod heavy, QA przeszkód, chunków, GIS, szwów oraz import Win64 i VQA High clear/overcast z przejazdem. Brak sceny bazowej tego pola. Po odbiorze lider dodaje kafel do region_menu, region_catalog, build_regions i uzgadnia route_links i tile_graph dla potwierdzonych portali.

## Odtworzenie pomiarów w worktree z dostępem do źródeł

~~~powershell
$rid = 'bialystok-krywlany-olmonty'
$wg = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
pwsh -NoProfile -File artifacts/codex-bialystok-prep-s25/stage-tile.ps1 -Region $rid -Root $PWD -CheckOnly
& $wg -B artifacts/$rid/inspect_inputs.py
& $wg -B -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~
