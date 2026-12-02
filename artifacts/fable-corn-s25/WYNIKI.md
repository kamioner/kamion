# fable-corn-s25 — kukurydza jak zielone ściany / prostopadłościany

Gałąź `fable-corn-s25` (z main `30796c503`). Zgłoszenie: `artifacts/regen-wave-19-s25/vqa/after/dw671-jezewo-03/clear/chase.png`
(prawa strona kadru; wycinek: `przed_unity_dw671-jezewo-03_chase_wycinek.png`).

## Przyczyna

Kukurydza to karty alfa-clip z `tools/worldgen/streetscape/field_crops.py` (materiał `verge_tufts`, warstwa `banks`),
tekstura z `tools/worldgen/streetscape/verge_atlas.py`. Rozkład kart (rzędy co 1,5 m, margines łanu r4) był w porządku —
winna była sylwetka samej karty i jedna płaszczyzna wierzchołków:

1. **Komórki „ściany" atlasu były wypełnionym prostokątem.** Zmierzone na starym atlasie: krycie 93–96 % między kolanem
   a wiechą, w skrajnych 15 cm komórki tyle samo co w środku (0,95 / 0,94), linia wiech ±0,1 m. Rośliny były malowane
   z zawijaniem przez całe 3 komórki, a karta mapowała dowolne 2 sąsiednie — więc liście były cięte pionową linią na
   granicy komórki. Karta 3,2 × 2,2 m = pełny prostokąt z prostą górą i prostymi końcami; mipy zachowujące pokrycie
   (`mipMapsPreserveCoverage`) utrzymywały ten prostokąt także z daleka.
2. **Wszystkie karty łanu losowały wysokość z jednego zakresu 2,0–2,48 m**, bez zmienności przestrzennej — z kamery
   chase (ok. 6 m) wierzchy leżały w jednej płaszczyźnie, czyli „wieko" na ścianach.

Atrapa programowa (ten sam generator, rasteryzacja kart z alfa-testem 0,5 i doborem mipa) odtwarza wygląd z Unity:
górna połowa `mock_chase_przed_po.png`.

## Zmiana (u źródła, tylko Python generatora)

`verge_atlas.py`
- Ściana malowana jako **dwie całe kępy** (`MAIZE_CLUMPS`): komórki 0–1 = karta rzędu (3,2 m), komórka 2 = karta
  krótka (poprzeczne, margines). Karta nigdy nie tnie kępy.
- Każda roślina w całości w swojej kępie: skrajne łodygi 0,24–0,42 m od końca, liście wychodzące poza koniec są
  skracane (albo odwracane do środka poniżej 45 % długości), kolby i wiechy też — koniec karty to czubki liści, nie
  linia (`MAIZE_END_*`).
- Nierówna linia wiech: profil grup roślin (3 fale, `MAIZE_TOP_WAVES`), rozrzut, 8 % roślin karłowatych, niższe
  i rzadsze rośliny przy końcach kępy („ramiona", `MAIZE_NOTCH_*`). Zmienność w skali, która przeżywa mipy.
- Układ atlasu (4 komórki, 2048×1024, komórka 3 = pojedyncze rośliny marginesu) bez zmian.

`field_crops.py`
- `maize_growth()`: dwa szumy EPSG:2180 (8 m i 27 m) skalują wysokość każdej karty ×0,80–1,03 (płaty słabszego
  wzrostu); funkcja położenia, więc sąsiednie kafle zgadzają się na szwie. Dotyczy kart rzędów, poprzecznych i marginesu.
- `_cell_uv`: karta mapuje całą kępę (2 komórki → kępa rzędu, 1 → kępa krótka).
- `MAIZE_CARD_LAP_M = 0,55`: karta rzędu dłuższa od podziałki o 0,55 m — kępa rzednie na końcach, bez zakładu byłaby
  przerwa na każdym styku.
- Liczba kart i trójkątów bez zmian (budżet `test_maize_cards_stay_in_the_triangle_budget` przechodzi).

`art-source/world/textures/verge_tufts.png` — przegenerowany (`VF.export_textures`).

Nie ruszane: shader, materiał, importer Unity, ProjectSettings, LOD (karty są w `banks` = LOD0/LOD1 jak dotąd).
Wiatru nie dodawałem — to zmiana shadera PlotKit wspólnego dla całej roślinności kartowej, poza zakresem tej poprawki.

## Liczby przed → po (atlas, kępa rzędu / kępa krótka)

| miara | przed | po |
|---|---|---|
| krycie skrajnych 15 cm (pas 30–85 % wysokości) | 0,95 / 0,94 | 0,04 / 0,06 |
| krycie wnętrza kępy | 0,94 / 0,93 | 0,95 / 0,96 |
| odch. std. pierwszego teksela od końca (prostość krawędzi) | 0,006 m | 0,098 / 0,067 m |
| „ramiona" (górne rogi) wobec środka | 0,82 wobec 0,80 | 0,06–0,20 wobec 0,66 |
| linia wiech na mipie 4, rozstęp | 0,375 / 0,225 m | ok. 1,1 / 0,4 m |
| wysokość kart rzędów w łanie, p95−p5 (odch. std.) | 0,43 m (0,14) | 0,71 m (0,21) |

## Testy

- Nowy: `tests/gis/test_maize_silhouette_s25.py` (6 testów: kępy = komórki mapowane przez karty, karta nie jest
  prostokątem, linia wiech nierówna także na mipie 4, rośliny całe w kępie, wzrost płatami i zgodny na szwie,
  wierzchy kart nie w jednej płaszczyźnie).
- Zmienione asercje (zamierzona zmiana kontraktu): `test_fields_r3_0334.py` (wysokość × wzrost, długość karty
  z zakładem), `test_fields_r4_0334.py` (krycie komórki ściany 0,60–0,88 zamiast > 0,85).
- `wgpy.cmd -m pytest -q tests/gis -k "verge or field or maize or crop or atlas or flora or tuft"` → **232 passed**.
- `tests/gis/test_water_0213.py::test_regions_and_isolation` pada także bez tej zmiany (lista regionów, niezwiązane).
- ruff: 2 zastane uwagi w tych plikach (nieużywany import `paved`, `a = a2`), nowych brak.

## Obrazy

- `przed_unity_dw671-jezewo-03_chase_wycinek.png` — stan zgłoszony (Unity).
- `atlas_przed_po.png` — wiersz kukurydzy atlasu na tle nieba: przed (pełna rozdzielczość, mip 4), po (to samo).
- `mock_chase_przed_po.png` — atrapa programowa łanu z ok. 6 m, góra przed / dół po.
- `mock_far_przed_po.png` — z ok. 120 m; `mock_wnetrze_lanu_przed_po.png` — kamera 2,5 m wewnątrz łanu.
- `mock_render.py` — skrypt atrapy (`wgpy.cmd mock_render.py <tools/worldgen> <prefiks_wyjścia>`).

Atrapa nie jest renderem Unity: brak oświetlenia PlotKit, mgły, cieni, terenu z malowanymi rzędami (tło to jednolity
kolor, więc prześwity przy patrzeniu wzdłuż rzędów wyglądają w niej gorzej niż w grze). **Renderu Unity nie robiłem**
(trwa fala regeneracji, slot heavy).

## Co ma zrobić lider

1. **Przebudować kafle z kukurydzą** — zmieniła się geometria kart (wysokości, długość, UV), nie tylko tekstura.
   Sam nowy atlas na starych kaflach dałby połowie kart rzędów UV 1–3, czyli pół kępy rzędu + kępę krótką
   (jeden koniec ucięty) — bez regeneracji nie wdrażać.
2. Render kontrolny po regeneracji: `dw671-jezewo-03` kamera `chase` (ta ze zgłoszenia) + `edge-north`/`edge-east`,
   oraz `dw671-tykocin-03 edge-north` (wcześniejsze uwagi krytyka o ścianach bloków). Sprawdzić: brak prostokątów
   i prostych pionowych końców kart, falująca linia wiech, czy przy patrzeniu wzdłuż rzędów nie widać za dużo ziemi.
3. Jeśli łan z bliska okaże się za rzadki: `MAIZE_CARD_LAP_M` (zakład) w górę albo `MAIZE_END_STALK_M` w dół;
   jeśli za „kopiasty": `MAIZE_NOTCH_H` bliżej 1. Wszystko WORKING_VALUE.
