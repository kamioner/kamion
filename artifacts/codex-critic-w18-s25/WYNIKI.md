# Wyniki zadania codex-critic-w18-s25

**Bramka wizualna High PASS · 18/18 par.** W Mońkach usunięto jasny klin pod ogrodzeniem. W C przygaszono berberys w obu kamerach i pogodach. Obrzeże S8 odbieram częściowo. Ciemny rant ustąpił, ale widoczna skarpka wymaga ujęcia z poziomu drogi. Na Rynku Tykocina potwierdzono utrzymanie ramek i układu tablic, ciągłości kostki oraz stylizowanych latarni. [Werdykty i wycinki](CRITIC.md)

| Kontrola | Przed | Po |
|---|---|---|
| Mońki, średnie RGB klina, clear | 152,5 / 162,3 / 105,0 | 82,3 / 91,0 / 58,8 |
| Mońki, średnie RGB klina, overcast | 106,3 / 116,5 / 63,6 | 50,0 / 58,2 / 33,3 |
| C, średnie RGB berberysu, clear | 105,6 / 13,9 / 13,4 | 83,9 / 58,2 / 53,5 |
| C, średnie RGB berberysu, overcast | 64,1 / 8,5 / 8,5 | 45,7 / 26,1 / 23,8 |
| Materiał dowodowy | 18 klatek High | 18 klatek High |

Pomiary pochodzą ze stałych próbek w źródłowych PNG. Materiał obejmuje 6 kafli i 9 kamer, 18 plansz SBS 960 × 270 px oraz 22 obejrzane pary wycinków. [Pomiary i współrzędne](pomiary.txt) · [Źródła przed](../regen-wave-18-s25/vqa/before/) · [Źródła po](../regen-wave-18-s25/vqa/after/)

**Bramki budżetowe.** Archiwum finału fali ma 62 PASS. Powtórka czterech plików przez `wgpy.cmd` w tym worktree dała 61 PASS i 1 FAIL. `test_hero_bridge.py::test_asset_matches_spec` zgłasza stary hash specyfikacji w metadanych wiaduktu Bieżeństwa. Pliki testu i zasobu są identyczne z bazą tej gałęzi `ee4fb1023`. Metadane w commicie `85487442a` z zadania GIS2 mają hash specyfikacji oczekiwany przez test i ten sam SHA-256 GLB co plik na dysku. Pełny GIS fali 18 ma 3323 PASS i 2 FAIL, w testach map aut i skarp DDR. [Budżety z fali](../regen-wave-18-s25/logs/budgets.log) · [Lokalna powtórka](budgets.log) · [Pełny GIS fali](../regen-wave-18-s25/logs/pytest_gis.log)

**Pliki.** W gałęzi `codex-critic-w18-s25` zapisano `STATUS.md`, `CRITIC.md` i `WYNIKI.md`. W katalogu dowodowym zapisano też `sbs/`, `detale/`, `pomiary.py`, `pomiary.txt` i `budgets.log`. Kopia kompletu jest w `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-critic-w18-s25`.

**Otwarte.** Poza oceną pozostają z-fighting i mora w ruchu, znana wisząca roślina w `drive-kozince`, chodnik przy moście na Narwi i przejezdność szwów. Odbiór bazuje na dostarczonych klatkach Visual QA. Unity, ponowny render oraz build #11 były poza zakresem tej recenzji.

**Następny krok lidera.** Po integracji zgodnych metadanych wiaduktu powtórzyć cztery bramki. Odbiór poprawki skarp DDR oprzeć na dodatkowym ujęciu z poziomu drogi na S8 i na kadrach odcinków C wskazanych przez audyt GIS w obu pogodach.

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```
