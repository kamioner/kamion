# Dogrywka #12 po build12-redo2

**Wynik planowania:** 3 kafle do pełnego eksportu i 1 obowiązkowa kotwica runnera. Tryb `Plan` dla `build12-delta2` zwrócił 4 wiersze i 20 913 s (5 h 49 min). Katalog przebiegu nadal nie istnieje, a rejestr worktree pozostał bez zmian. Gałąź `codex-build12-delta2-s25`. Dane wejściowe przypięto do `main` `cf3f7948273c8fe1b9c6708abffb904c77c5062d` i migawki DW669 `019163f42e9509a2c76f1116c39408e215a084f9`. [Kolejka](queue.csv) · [Plan](plan.csv) · [Kontrola zapisu](plan-check.txt) · [Historia zmian](scope-history.txt)

## Pełny eksport i odbiór szwów

| Kafel | Powód | Czas kroków redo2 |
|---|---|---:|
| `monki` | Obowiązkowa kotwica runnera z audytem NMT. Zależność techniczna przebiegu. | 4550 s |
| `dw669-wiadukt` | Skarpa, skrajnia pod wiaduktem, lica murów i rozdzielenie trójkątów górnego pobocza. | 8515 s |
| `dw669-starosielce` | Skarpa obu przejazdów, mury, przyczółki i pomost chodnika. Pełny eksport po Wiadukcie. | 6882 s |
| `dw678-09` | B-265, `a17d5f8f7`. Osadzenie korpusów, skrzydeł i podpór mostu w Bokinach, High/Low i kolizja. | 966 s |

- `road_cutting` uruchamia poprawkę na dwóch kaflach DW669. Po scaleniu porównać końcowy diff z migawką, zwłaszcza overridy i sposoby wywołania generatora. Zmiana B-265 obejmuje też most w Osowcu (`dk65-grajewo-09`, etap 3). Kafel nie występuje w kolejce 81 ani nie ma wymaganych przez runnera produktów wejściowych w drzewie `main`. Wyeksportować go przy budowie etapu 3.
- Graf runnera stosuje styk bbox albo przecięcie rozszerzonego pierścienia z bbox w dowolnym kierunku (4600,482 m). Pełny graf wskazuje 22 różnych sąsiadów poza kolejką pełnego eksportu. Do odbioru szwów dołączyć dziewięć kafli ze stykiem lub nakładką bbox: `bialystok-krywlany`, `bialystok-porosly`, `dw669-bacieczki`, `dw669-paderewskiego`, `dw678-01`, `dw678-02`, `dw678-08`, `dw678-10`, `dw678-11`. Sprawdzić również wspólny szew Wiadukt–Starosielce. Pozostałe 13 zależności pierścienia wykorzystać jako kontekst i do przeglądu widoczności. Graf runnera steruje synchronizacją wejść w kolejce. Zmiany podpór i skarp są lokalne, a położenie krawędzi i tras sąsiadów trzeba potwierdzić przy odbiorze. [Krawędzie grafu i powody](neighbors.csv)
- Budżet C jest już po `99b321a80`. `bialystok-industrial-c` jest w kontekście Starosielc. Zachować osiem przejętych GLB High i objąć C bramkami budżetu przy odbiorze. Zmiana `fidelity/metrics.py` z historii zmienia pomiar, a poprawka `plots.py` należy do już włączonej dogrywki C.

## 81 manifestów dalekiego planu

**Odtworzenie pochodzenia build12-redo2 nie wymaga eksportu GLB.** Audyt odtworzył **81/81** historycznych plików bajt w bajt z istniejącego manifestu, jego pól powtórzonych w przejętym `generated/far_field_qa.json` i sumy lokalnego `buildings.geojson`. Sprawdzenie użyło `lane_sha` z [source-manifests.csv integracji](../codex-build12-integ-s25/source-manifests.csv). Takie manifesty muszą zachować odciski tras rzeczywiście użytych przez tory. Są właściwe dla ich istniejącego eksportu, ale nie odzwierciedlają wspólnej migawki tras.

**Uzgodnienie z końcowymi trasami** wymaga sprawdzenia maski, bo generator filtruje obrysy budynków przed i po kompresji oraz przekazuje wynik do masek apron. Audyt dopasował każdą odmienną sumę do konkretnego bloba tras z bazy albo integracji. Przed uzgodnieniem 81 kafli ma po 2–9 różnic hashy. Po uzgodnieniu wymagane jest 0 różnic względem jednej finalnej migawki. [Audyt per kafel](far-field-audit.csv) · [Kolejka uzgodnienia](far-field-queue.csv) · [Kod audytu](audit.py)

| Liczba | Działanie na migawce sprawdzonej w tym zadaniu |
|---:|---|
| 4 | Daleki plan odtwarza się razem z pełnym eksportem czterech wierszy runnera. Sprawdzić jego odciski ponownie po ustaleniu wszystkich tras. |
| 3 | `dw671-jezewo-02`, `dw671-tykocin-08`, `dw678-13`. Globalna suma bbox i buforów tras jest topologicznie identyczna. Jeśli końcowe trasy utrzymają tę równoważność, wystarczy zmienić odciski w SourceManifest i w `far_field_qa.json`, zachowując istniejące GLB i apron. |
| 4 | `s8-04` + `s8-05` po 54,556 m², `s8-07` 224,940 m², `s8-08` 102,383 m² symetrycznej różnicy masek wewnątrz pierścienia 4200 m. W pierwszej kolejności sprawdzić pełne prostokąty budynków. Przy różnicy w zakwalifikowanych budynkach uruchomić wyłącznie eksport far-field. |
| 70 | Różnica masek wypada poza pierścieniem. Generator ogranicza środki budynków, a pełny prostokąt może wyjść poza pierścień. Potwierdzić równoważność na prostokątach z cache albo zastosować eksport samego far-field. |

Kontrola rozstrzygająca po ustaleniu końcowych tras. Dla każdego niepewnego kafla odtworzyć obie maski wykluczeń w lokalnym EN, dodać jego `region_building_exclusion` i porównać wynik `building_rectangle_outside_region` dla każdego `rect` w prywatnej kopii `far_field_gis_cache.json`. Uwzględnić obrys przed i po kompresji. Przy identycznym zbiorze i potwierdzonych pozostałych wejściach far-field, w tym własnym profilu brzegu, odświeżyć wyłącznie obie kopie `inputs_sha256`. Przy różnicy albo braku dowodu zgodności odtworzyć parę GLB, apron, SourceManifest, QA i sekcję `far_field` w world manifeście w jednym przebiegu. Do `build_world` nadal wystarczają cztery wiersze `queue.csv`. Liczba zmienionych par GLB dla pozostałych kafli jest **UNVERIFIED**. Bez sprawdzenia obrysów bezpieczny zakres obejmuje do 74 eksportów samego dalekiego planu, przy założeniu utrzymania trzech identycznych masek.

## Miejsce i czas

| Pozycja | Pomiar lub szacunek |
|---|---|
| C: | Wolne **55,96 GiB**. Pełna kolejka ma **3,887 GiB** zweryfikowanych produktów redo2. Same dwa GLB dla 74 kandydatów mają **0,393 GiB**. **44,28 GiB** to dolna granica z rezerwą 40 GiB. Przed `Prepare` sprawdzić rzeczywisty rozmiar całych czterech katalogów `derived/<kafel>`, które runner kopiuje także z pomocniczymi plikami, oraz miejsce na logi i PNG. |
| E: | Wolne **85,21 GiB**. Jeden tor szacunkowo **108,8 GiB** (historyczny komplet 56,80 + 12 GiB na przyrost + 40 GiB rezerwy), brakuje ok. **23,6 GiB** przy tej bazie. Dwa tory ok. **177,6 GiB**. Progi i wielkość obecnej kopii są `WORKING_VALUE`. Przeliczyć siedem drzew podanych w README/runtime runnera, bez obniżania rezerw na podstawie tych szacunków. |
| Czas | Pełna kolejka ~**5 h 49 min** na jednym torze z sumy udanych kroków redo2. Historyczne przygotowanie pierwszego toru ~**24 min**, sam ciepły eksport 74 teł łącznie **760,5 s** (6,5–20,2 s/kafel). Odbiór, przejazd, testy, kopiowanie i ewentualny zimny cache wydłużą przebieg. Na pracę lidera przyjąć **7–8 h WORKING_VALUE**, bez kolejki slotów i ewentualnych powtórek. [Czasy kroków](historical-timings.csv) |

## Polecenia dla lidera po scaleniu DW669

Uruchomić z checkoutu lidera po przypięciu zatwierdzonego SHA i potwierdzeniu, że cztery bazowe eksporty, sceny do VQA oraz wejścia NMT Moniek są dostępne. Wykonać kolejno na pierwszym planie. Runner sam pobiera sloty dla ciężkich etapów i Unity.

```powershell
$runner = 'artifacts/lead-s25/redo-runner/redo-runner.ps1'
$queue = 'artifacts/codex-build12-delta2-s25/queue.csv'
$base = git rev-parse --verify 'main^{commit}'
git merge-base --is-ancestor a17d5f8f7 $base
git merge-base --is-ancestor 99b321a80 $base
git log --oneline e46d3f5cf..$base -- tools/worldgen Data/Regions art-source/world
pwsh -NoProfile -File $runner -Action Plan -Base $base -Queue $queue -RunId build12-delta2 -Lanes 1
# Po kontroli miejsca, rewizji skarpy i wejść:
pwsh -NoProfile -File $runner -Action Prepare -Base $base -Queue $queue -RunId build12-delta2 -Lanes 1
pwsh -NoProfile -File $runner -Action Lane -RunId build12-delta2 -Lane 1
```

Po `Lane` ustalić końcowe trasy w prywatnym projekcie integracyjnym i uzgodnić far-field według CSV. Jeśli etap wymaga samego eksportu tła, wykonać polecenia w prywatnym checkoutcie z kopią `derived`. Przykład dla pierwszego kandydata po potwierdzeniu potrzeby eksportu:

```powershell
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner build12-delta2-far-field
if ($LASTEXITCODE -ne 0) { throw 'Brak slotu heavy' }
try {
    & 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B tools/worldgen/streetscape/far_field.py --region s8-04
    if ($LASTEXITCODE -ne 0) { throw 'Eksport far-field przerwany' }
} finally {
    pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner build12-delta2-far-field
}
```

Przed publikacją zweryfikować zgodność hashy GLB i manifestów, KNAV/KRTG, katalog i wszystkie cztery testy na spójnym stanie. Obejrzeć własne PNG przed i po w High clear/overcast. W Starosielcach sprawdzić dwa przejazdy i krótszą trasę kontrolną, w Wiadukcie skrajnię i stopę muru, w Bokinach oba przyczółki i filary także z boku. Po odbiorze i wstrzymaniu dostępu do publikowanego cache lider może wykonać:

```powershell
& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -X utf8 -B -m pytest -q -p no:cacheprovider tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
pwsh -NoProfile -File $runner -Action Publish -RunId build12-delta2
```

`Publish` obejmuje cztery wiersze runnera. Przed jego wykonaniem sprawdzić, czy cztery wersje w torze mają zatwierdzone odciski końcowych tras. Jeśli któryś z nich został uzgodniony w projekcie integracyjnym, przejąć z tego projektu uzgodniony zestaw zamiast nadpisywać go starszą kopią toru. Produkty powstałe poza kolejką wymagają osobnego przejęcia parami z pasującymi manifestami, a pliki wersjonowane trzeba przejąć z właściciela kafla. Bez potwierdzenia połączenia tras, testów i obrazu nie publikować.

W tym zadaniu obejrzano archiwum redo2 High clear/overcast w obu fazach. Wiadukt pokazuje nierówną stopę muru, a kamera w Bokinach nie kadruje podstaw podpór. Świeże rendery, eksporty, importy, testy GIS i publikacja nie były uruchamiane. Stan budżetu na przyszłej rewizji pozostaje **UNVERIFIED**. Zmieniono tylko `STATUS.md` oraz pliki dowodowe i plan pod `artifacts/codex-build12-delta2-s25`. [Starosielce](archiwum-dw669-starosielce-chase.png) · [Wiadukt](archiwum-dw669-wiadukt-route-s0525.png) · [Bokiny](archiwum-dw678-09-route-s1046.png)
