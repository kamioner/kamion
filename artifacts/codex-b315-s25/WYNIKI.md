# B-315 · zgodność scen regionów #12

**Wynik: PASS offline.** Gałąź `codex-b315-s25`, baza `d8e750e81`, poprawka `381fcf479`. Sprawdzenie kodu, HANDOVER i raportów wykazało, że na tej bazie B-315 nadal występował.

- Ścisła bramka `build12-scope.py --mode scenes --log` wymaga kanonicznych ścieżek Low, Low Tile, High i High Tile dla każdego regionu planu, niezależnie od plików scen na dysku. Wypisuje każdą brakującą i nadmiarową ścieżkę pod `Assets/_Generated/World/`. Ogólne CLI zachowuje dotychczasową kontrolę.
- Pełne syntetyczne logi przechodzą przed i po: **68/81 regionów**, **272/324 sceny regionów**, **274/326 wpisów** z Boot i DrivingLab. Dodanie samego `World_other_High_Tile` daje **275/327 wpisów**, kod **0 → 1** i **0 → 1** komunikatów. Zamiana `WorldC_High_Tile` na obcą scenę przy tej samej liczbie wpisów daje **1 → 2** komunikaty, o braku i nadmiarze.
- Testy regresji przed → po: **6 PASS, 14 FAIL → 20 PASS**. Pełny przebieg po zmianie: **236 PASS**, w tym `tests/dist` oraz `test_budget_0221.py`, `test_typology_0238.py`, `test_world_v31.py` i `test_hero_bridge.py`. [Próba przed](pytest-before.txt) · [Testy po](pytest-after.txt) · [Odtworzenie](replay.py)
- Zmienione pliki: `scripts/check-build-scenes.py`, `scripts/build12-scope.py`, `tests/dist/test_build12_region_scenes.py`, `STATUS.md` oraz raport z dowodami. Źródła kryterium: [runda 15](../codex-backlog-r15-s25/WYNIKI.md), [plan #12](../../docs/owner/BUILD-12.md), [ADR 0235](../../docs/adr/0235-streaming-kafli-addytywny.md), [ADR 0261](../../docs/adr/0261-build-windows.md).
- Obejrzane PNG przedstawiają tę samą próbę offline przed i po. Unity, build świata i visual-qa High clear/overcast nie były uruchamiane. Odbiór rzeczywistego logu #12 pozostaje `UNVERIFIED`. Kafle do odświeżenia z powodu B-315: **0**.

![Przed zmianą](przed.png) ![Po zmianie](po.png)

**Dla lidera po publikacji #12.** Po przejęciu commitów sprawdź log rzeczywistego buildu Win64 z `build.json` poleceniem poniżej. Ustaw `$stage` na 1 lub 2 zgodnie z paczką i potwierdź kod 0 oraz zgodność 272 lub 324 ścieżek regionów. Jeżeli bramka wykryje różnicę, porównaj wskazane ścieżki z listą `[BUILD] ... scenes=[...]` przed ponownym importem lub buildem.

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -B scripts/build12-scope.py --stage $stage --mode scenes --log $meta.log
```

| B-315 | #12 / sceny regionów | PASS offline na 68 i 81 regionach. Ścisła kontrola zgłasza brakujące i dodatkowe ścieżki czterech wariantów. Odbiór logu playera po przejęciu zmian. |
