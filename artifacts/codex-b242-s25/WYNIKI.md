# B-242 · audyt pasa wspólnego

- **Odbiór offline zaliczony.** Zmiana na gałęzi `codex-b242-s25`, commit kodu `96f6548a3`, baza `27b19e610`. HANDOVER i wcześniejsze raporty nie wykazały realizacji tej pozycji.
- W syntetycznej próbie way 42 audyt przed zmianą odkładał 2 tagi wspólne do `extra`. Po zmianie rozlicza 3 pasy jako **1 forward + 1 backward + 1 wspólny** i pokazuje 1 wpis skrętu pasa wspólnego. Przekrój generatora ma w obu próbach 2 forward i 1 backward. Audyt wykazuje brak wejścia P-8 dla pasa wspólnego oraz pominięcie P-8 w kierunku forward przy 1 wpisie OSM na 2 pasy generatora.
- PBF 261108 z SHA-256 zgodnym z manifestem, © OpenStreetMap contributors, ODbL 1.0. W całym pliku 17 dróg z `lanes:both_ways` i 12 z `turn:lanes:both_ways`. Przecięcie geometrii z granicami w EPSG:2180 dało **0 way i 0 wlotów w C oraz 0 way i 0 wlotów w Dojlidach**. Brak identyfikatorów w tych granicach wynika ze skanu źródła. [Skan PBF](pbf.json) · [Skrypt próby](proba.py)
- Obejrzano obie plansze diagnostyczne wygenerowane z wyników audytu. [PNG przed](przed.png) · [PNG po](po.png) · [JSON przed](przed.json) · [JSON po](po.json)
- Pytest przez `wgpy.cmd` dał **7/7 nowych prób, 77/77 testów budżetowych**. Pełny przebieg dał 132 zaliczone, 1 spodziewany xfail i 1 zastany błąd aktualności `fidelity_qa.json` dla C. Wejścia i kod sprawdzania hashy są identyczne z bazą. [Log pytest](pytest.txt)
- Zmienione pliki obejmują `tools/worldgen/fidelity/metrics.py`, `tests/gis/test_road_fidelity.py`, `docs/adr/0075-road-fidelity-osm-ortho.md`, `STATUS.md` oraz raport i dowody w `artifacts/codex-b242-s25/`.
- Kafle do odświeżenia po B-242: **brak**. Przebudowy, importu, Unity i kadrów High clear/overcast nie wykonywano. Zgodność P-8 w obrazie gry pozostaje `UNVERIFIED`. Plansze PNG przedstawiają próbę offline.
- Po publikacji #12 lider może przejrzeć zmianę przez `git show 96f6548a3 -- tools/worldgen/fidelity/metrics.py tests/gis/test_road_fidelity.py docs/adr/0075-road-fidelity-osm-ortho.md`. Po integracji odświeżyć zastany raport fidelity C przez `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -B tools/worldgen/fidelity/run.py --region bialystok-industrial-c`.
- Kontrola regresji Unity po #12. Po zajęciu slotu heavy porównać na #12 i po integracji kadry `driver_andersa_to_putry` oraz `stretch_04` z `pwsh scripts/visual-qa.ps1 -Scene WorldC -Tier High -Lighting clear -Cameras driver_andersa_to_putry,stretch_04` i powtórzyć dla `overcast`. Sprawdzić położenie i liczbę widocznych strzałek. Zwolnić slot po przebiegu.

Proponowany wpis do backlogu

| ID | Status | Dowód |
|---|---|---|
| B-242 | Odbiór offline zaliczony, integracja po #12 | Przypięty PBF C/Dojlidy 0/0 dróg z tagami pasa wspólnego. Próba 3 = 1+1+1 ujawnia wspólny pas i ograniczenie P-8. 7/7 prób. |
