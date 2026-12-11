# ADR 0060 - Dark accents of the world (sky occlusion, ground grime, dark noise cassettes), clipped berberis band, grass chroma (D38), stones in the Bieżeństwa ring centre

Status: accepted (2026-11-10); N-2 target not met, see Evidence

## Context
Review r7 §10 / §14 (pkt 5, 7) and r8: N-2 "milky" world - p10 of the overcast control frames 35-37 % luma against
22.7 % in the CC0 Bieżeństwa photo (acceptance: mean p10 <= 28 at p50 +-3, without darkening everything); N-4 / N-22
berberis reads as a red sofa / brick carpet with straight seams (acceptance: 0.5-0.7 m, narrow band, straight side
without "sausages", lighter shoot tips, p50 18-24, sigma in the mask >= 5, close-up R-B 9-13, sat <= 40). Owner
decisions D38 (grass albedo saturation 35-40, material only), D37 (relative paint cap), D42 (Mapillary CC BY-SA
photos as reference only).

## Decision
1. **Sky occlusion data** (`_SkyOcc`, Kamion/World PBR and Kamion/World Surface, default 0 = old look). The world is lit by
   the sky SH and a sky reflection probe, no screen-space AO. Manifest key `sky_occ: [down, horizon]` (importer
   `RegionImporter.CreateMaterial`): down-facing faces (deck soffits, eaves, canopy / balcony undersides, window reveal
   heads) get `1 - down * max(-n.y, 0)` of the ambient (the ground they see is shaded by the same structure); glazing
   gets `1 - horizon` of the near-horizontal reflection (R.y < 0.45: a window sees the street, not the horizon sky).
   Rule in `streetscape/materials.py` (structures [0.5, 0], glass [0, 0.6], far facades [0.5, 0.6]); bridge soffit 0.6.
   Never on cars, ground, vegetation, decals, collision.
2. **Ground grime** (`_GRIME`, WorldPBR, paving / behaton / yard concrete / slabs / yard + path asphalt): dirty joints
   on all tiers (Var.B, Low had joint dirt only through the Medium+ jitter block) and damp / oily hollows in the low
   spots (Var.R) of the macro wear patches (~16 % of the area, x0.58-0.62 albedo, gloss 0.62). Carriageways
   (`_ROADWEAR`): damp lowest 0.25 m of the gutter and an oil / soot drip band between the wheel paths (`_DripBand`
   0.22 aged, 0.06 SMA). Low +1 fetch (Var) on grime materials only.
3. **Leaf cards** (`Kamion/Vegetation _CrownShade` 0.5): the lower crown sees less sky; card normals are crown-radial
   (make_trees.py), so the ambient is scaled by the card's height on the crown. Impostors / HLOD keep their baked
   visibility.
4. **Noise cassettes** `noise_panel` albedo 0.30 -> 0.05 (dark powder-coated absorbers; Mapillary 2018-07 / 2024-07 at
   g3b_eye_s1482 / s1632 read near-black under the glass panes). The largest single source of real dark pixels on G3-B.
5. **Berberis** (`streetscape.plantings`): height 0.5-0.65 m; a 1.1-1.4 m band along the traced bed's centre line (mid
   points of cross-sections perpendicular to the long axis, smoothed, buffered, kept inside the bed with a 0.3 m lawn
   rim) instead of the whole 3-8 m bed (the wide flat top + crown relief below the core top gave the seams and the
   sofa); `clipped` profile (straight side, ~6 deg batter, 0.24 m rounded arris, flat top), lumps 0.025 m, dome 0.05,
   side shoots 12 %, edge shoots leaning out 0.5-1.1 rad; texture: deeper inner leaves darker (deep 0.45) and 40 % of the
   outer leaves light copper-tan (146, 88, 64 sRGB) - the photo's lighter tips. Profiles `cushion` / `box` unchanged
   for other species. Override key `band_m` per bed.
6. **Ring centre of Rondo Bieżeństwa** (authored override `biezenstwa-plantings`): `fill: stones` (`bed_stones`,
   gravel_compacted set) without shrubs: Mapillary 2020-08-15 photos 201270605169291 / 2818555625124739 /
   3970163613102941 (CC BY-SA, reference only, D42) show loose stones under the viaduct, not soil with red shrubs.
   Hedge beds on the lawns stay (dark-red hedge visible in 2818555625124739).
7. **Grass chroma (D38)**: `GRASS_CHROMA` 1.40 on the summer albedo of `grass_verge` about its own luminance (hue and
   mean luminance kept; the engine takes the hue from the set), `_GrassFill` re-measured. No post / exposure change.
8. **D37**: no QA / test had a hard 217 cap (only a comment in `test_streetscape_r6.py`, updated to the relative rule).

## Evidence
Editor renders, `scripts/visual-qa.ps1 -Scene WorldC`, 50 world cameras (cab-/truck-/hedge_ excluded), metric
`scripts/dark-accents.py` (Rec.709 luma on sRGB, %, mean over frames); data in `artifacts/world-r8/*_metrics.json`,
frames in `artifacts/world-r8/{before,after1..after4}/<Tier>-<light>/`, montages in `artifacts/world-r8/montage/`.

| set | p10 ov Low / Med / High | p50 ov Low / Med / High | p10 clear Low / High (p50) | grass sat ov Low / High |
|---|---|---|---|---|
| before (f9143ba) | 34.0 / 36.4 / 36.0 | 50.2 / 52.2 / 52.0 | not rendered | 26.7 / 25.0 |
| after2 (49eabe6) | 32.3 / 34.6 / 34.4 | 50.0 / 52.1 / 51.9 | - | 39.5 / 37.3 |
| after3 (0657910) | 32.3 / 34.6 / 34.4 | 50.0 / 52.1 / 51.9 | - | 38.5 / 36.2 |
| after4 (8338bc3) | 32.3 / - / 34.4 | 49.9 / - / 51.9 | 26.9 / 27.8 (46.9 / 48.9) | 38.4 / 36.2 (clear 43.4 / 40.8) |

- **N-2 NOT met** (target p10 ov <= 28, clear <= 25 at p50 +-3): -1.7 / -1.6 p10 at unchanged p50 (overcast); clear
  26.9 / 27.8. Diagnosis (p10 pixel masks, after3): in the G3-A / Kwadrat frames (p10 38-42, about 30 of 50 cameras)
  the darkest 10 % of the frame IS the near carriageway (asphalt_worn albedo 0.08, already at the low end of aged AC;
  luma ~38-42 at overcast). There is no darker 10 % to promote; the accents of this ADR (soffits, glazing, crown,
  grime, drip band) cover < 3 % of those frames. G3-B frames with the dark cassettes are already at p10 20-25.
  The Mapillary set (90 images in `Data/raw/mapillary/bialystok-industrial-c`, 2018-2024, mostly sunny) has median
  p10 13.9 / p50 47.0 / road 28.3 / sky 56.3: the photo darks are tree belts, cast shadows and an exposure that keeps
  the sky at ~56 instead of our ~90 (overcast, tonemapped near white). Asphalt was NOT darkened further: road / sky
  ratio game 42 / 90 = 0.47 vs photos 28 / 56 = 0.50. Reaching 28 at overcast needs global exposure / tonemap contrast
  (rendering-perf, owner decision) or more dark masses placed from data - both outside this ADR.
- **Glazing**: horizon occlusion 0.6 -> 0.9 (after4): office pane at g3a_ext34_s0214 sRGB 103 -> 84 (lin ~0.137 ->
  0.087); target 0.03-0.06 lin. not reached - what remains is the sky above R.y 0.45 (kept, physically right).
- **Berberis (N-4 / N-22)**, `scripts/hedge-metrics.py`, High overcast mask: s0362 p50 24.1, sigma 5.35, R-B 10.4,
  sat 33.8; hedge_a_close 22.5 / 5.1 / 8.9 / 31.4; photo-ground 24.5 / 3.5 / 9.8 / 31.6 (photo baseline p50 22.8).
  Height 0.5-0.65 m, 1.1-1.4 m band, no full-width seams (montage `hedge_a_close_before_after4.jpg`). Open: sigma < 5
  at distance, close-up R-B 8.9 (target 9-13). Mapillary p13 (2020-08-15) shows loose stones with a kerb on the bank
  right of the road under the viaduct where g3a_eye_s0362 has a hedge bed: needs a position check before replacing it
  (`montage/g3a_eye_s0362_vs_mapillary_p13.jpg`).
- **Grass (D38)**: sat overcast 36-38 (target 35-40), clear 41-43 (slightly above: the clear sky SH adds chroma).
- Tests: `pytest tests/gis` 165 passed; EditMode 137 passed / 0 failed / 2 inconclusive (TruckCabGlassTier, not this
  change) / 7 ignored. Frame budget (`streetscape_qa.json` mesh_budget): stretch_04 High 1.984 M tris (before 1.993 M,
  limit 2.0 M), Low 0.953 M.

## Consequences
- The p10 gap of ~4-6 points stays open as N-2; the next lever is not material work but overcast exposure / tonemap
  contrast (rendering-perf) and data-driven dark masses (tree groups per Mapillary p26 / p30 / p55, contact shadows
  under parked cars).
- Triangles: hedge band -9.3 k tris per frame; one new material (`bed_stones`).
- Shader: one more `shader_feature_local` (_GRIME) in WorldPBR; `_SkyOcc` / `_DripBand` / `_CrownShade` are uniforms.
- `_CrownShade` is serialized per material at creation (0.5); changing the shader default does not reach imported
  materials - drive it from the manifest if it is ever tuned.
- Phone: UNVERIFIED (no A16 / S24+ frames in this change). visual-critic review: pending (lider).

## Aneks B-575 · dobór kamer świata

`scripts/dark-accents.py` pomija identyfikatory `chase` i `chase-hud` oraz prefiksy `lamp-`, `plate-` i `trailer-`
przy obliczaniu metryk świata. Dotychczasowe filtry obejmują `cab-`, `truck-`, `hedge_`, końcówkę `_mask`
i identyfikatory zawierające `envcube`. Pusty zbiór kwalifikujących się kamer ma `n=0` i wartości `null`
dla niedostępnych metryk.

## Aneks B-613 · częściowy pomiar

Jeśli kwalifikujący się PNG jest nieczytelny, skrypt wypisuje katalog, ID kamery i przyczynę na stderr.
Podsumowanie podaje liczbę zmierzonych kadrów spośród kwalifikujących się PNG. W JSON każdy dotknięty
zestaw ma dodatkowe pola `status: "partial"` i `errors` z parami `camera_id` oraz `reason`.
Metryki obejmują zdrowe klatki. Przy samych błędach metryki zachowują format pustej próbki.
Skrypt kończy pomiar wszystkich katalogów i zapis JSON przed zwróceniem kodu 2. Bez błędów zwraca kod 0.

## Aneks B-653 · porównanie zestawów kamer N-2

Do odbioru N-2 użyj `scripts/dark-accents.py --compare <przed> <po> --json <raport>` osobno dla każdej pogody
i każdego profilu. Kod 0 potwierdza, że oba katalogi mają ten sam niepusty zbiór zmierzonych ID po filtracji
i wszystkie kwalifikujące się PNG odczytano. Progi p10 i p50 stosuje się do kompletnego porównania.
Kod 2 oznacza niekompletną próbę. Diagnostyka wskazuje oba katalogi oraz brakujące i nadmiarowe ID w katalogu
`<po>` względem `<przed>`. JSON zawiera stan w `comparison.status` oraz dostępne statystyki obu katalogów
w `sets`. Samodzielny pomiar bez `--compare` zachowuje dotychczasową listę zestawów w JSON.

### B-967 · pokrycie pomiaru D38

`--compare` podaje osobne `grass_comparison` w JSON oraz pokrycie D38 na stdout.
Do próbki wchodzi kamera z dostępnym `grass_sat` i udziałem trawy większym niż 2%
przed zaokrągleniem. Raport podaje `shared_ids`, `baseline_only_ids`,
`candidate_only_ids` i `shared_count`. Średnie `baseline_mean_sat` i
`candidate_mean_sat` liczy z niezaokrąglonych pomiarów wspólnych kamer.
Obie średnie mają wartość `null`, gdy nie ma wspólnych ID.

Stan pokrycia to `matched` dla jednakowych niepustych prób, `partial`
dla części wspólnej z dodatkowymi ID po co najmniej jednej stronie,
`no_overlap` dla braku części wspólnej przy co najmniej jednej niepustej
próbie i `empty` dla dwóch pustych prób. `sets[].mean` nadal obejmuje
samodzielne próbki. Werdykt luminancji w `comparison` i kod wyjścia
zachowują reguły B-653 i późniejszych kontroli PNG.

## Aneks B-663 · powielone kadry pod różnymi ID

W trybie `--compare` każdy katalog musi zawierać różne kadry dla różnych ID. Skrypt
sprawdza wymiary oraz odcisk natywnych próbek RGB przed skalowaniem do pomiaru.
Ponowny zapis obrazu z inną kompresją PNG daje ten sam odcisk. Te same
kadry mogą wystąpić po obu stronach porównania pod tym samym ID.

Każda grupa powielonych kadrów jest zgłaszana na stderr z katalogiem i listą ID.
JSON zapisuje grupy w `sets[].duplicate_camera_ids` w dotkniętym katalogu
i oznacza `comparison.status` jako `incomplete`. Skrypt nadal zapisuje wszystkie
zmierzone statystyki i zwraca kod 2. Samodzielny pomiar działa jak dotychczas.

### B-987 · powielone kadry między katalogami

Porównanie korzysta z tych samych odcisków natywnych próbek RGB i wymiarów
w obu katalogach. Każda para o identycznym odcisku i różnych ID trafia do
`comparison.cross_directory_pixel_collisions` oraz na stderr. Oba miejsca
podają ID i ścieżkę każdego PNG. Porównanie ma stan `incomplete` i kod 2.
Wszystkie statystyki zestawów i poszczególnych plików pozostają dostępne.
Oba ID każdej kolizji są wyłączane z próbek po obu stronach porównania D38.

## Aneks B-711 · natywne wymiary par kadrów

W trybie `--compare` każda kamera zmierzona w obu katalogach musi mieć tę samą
natywną szerokość i wysokość w obu PNG. Różne kamery mogą mieć różne rozdzielczości.
Skrypt zapisuje wymiary przed przeskalowaniem do pomiaru. Rozbieżność oznacza
`comparison.status: "incomplete"` i kod 2. Stderr oraz lista
`comparison.dimension_mismatches` w JSON podają ID, katalogi i oba rozmiary
w kolejności od katalogu bazowego do porównywanego. Rozmiary w JSON są parami
`[szerokość, wysokość]`. Raport zachowuje metryki obu zestawów.

## Aneks B-715 · nieprzezroczyste kadry N-2

W trybie `--compare` każdy kwalifikujący się PNG musi mieć pełną
nieprzezroczystość w natywnych wymiarach. Kontrola uwzględnia kanał alfa i
przezroczystość PNG wynikającą z użytych wpisów palety lub klucza koloru.
W 16-bitowych PNG klucz i alfa są sprawdzane z pełną precyzją próbek.
Odrzucony kadr jest opisany w `sets[].errors` oraz na stderr z katalogiem i ID
kamery. Jest wyłączony ze statystyk, zestaw ma stan `partial`, a porównanie
zwraca `incomplete` i kod 2. Raport zachowuje pomiary poprawnych kadrów.

## Aneks B-686 · skalowanie koloru żywopłotu

`scripts/hedge-metrics.py` rozpoznaje piksele maski magenta w rozdzielczości
źródłowej. Kolor próbki powstaje z biliniowego przeskalowania RGB przemnożonego
przez maskę i podzielenia przez tak samo przeskalowaną maskę. Piksele poza maską
mają wagę zero także w szczelinach węższych od piksela pomiarowego. Dobór próbek
nadal wykorzystuje maskę nearest-neighbor, szerokość 1024 px, erozję 2 px i próg
50 pikseli po erozji.

Historyczne wyniki p50, sigma, R−B i nasycenia mogą obejmować domieszkę tła oraz
zaokrąglenia z wcześniejszego skalowania RGB w 8 bitach. Przed porównaniem z nowym
pomiarem przelicz archiwalne pary kadr–maska nową metodą. Raporty bez źródłowych
PNG pozostają pomiarami historycznymi. Liczba i udział próbek są nadal porównywalne.

## Aneks B-718 · nieprzezroczyste kadry żywopłotu

`scripts/hedge-metrics.py --strict` wymaga pełnej nieprzezroczystości kadru
i maski w natywnych wymiarach, przed konwersją do RGB. Uwzględnia kanał alfa i
użyte klucze przezroczystości PNG. Odrzucony kadr ma status `non_opaque_frame`
i pola `role` oraz `file`. Maska zachowuje status `non_opaque_mask`. Skrypt
wypisuje ID i plik na stderr, zachowuje pomiary poprawnych par i zwraca kod 2.
W trybie zwykłym obowiązuje dotychczasowe przeliczanie RGB.

## Aneks B-819 · powielone kadry żywopłotu

`scripts/hedge-metrics.py --strict` porównuje wymiary i odciski natywnych
próbek RGB przed skalowaniem. Odcisk uwzględnia pełną precyzję PNG 16-bit
i cały kadr. Ponowny zapis z inną kompresją lub z pełną alfą zachowuje
tożsamość kadru. Każda poprawna para w grupie kopii dostaje status
`duplicate_frame`, ścieżkę `file` i listę `camera_ids`. Stderr podaje ID
i ścieżki całej grupy, a CLI zwraca kod 2. Pozostałe pary zachowują
dotychczasowe metryki lub statusy błędów. Tryb zwykły działa jak dotychczas.

## Aneks B-969 · powielone obszary masek żywopłotu

`scripts/hedge-metrics.py --strict` porównuje natywne wymiary i odciski
binarnych obszarów kwalifikacji magenty w parach z pomiarem. Odcisk powstaje
z tej samej maski źródłowej, której używa pomiar, przed skalowaniem i erozją.
Metadane, pełna alfa i zmiany RGB bez zmiany kwalifikacji pikseli zachowują
tożsamość obszaru. Maski o równej liczbie pikseli mogą mieć różne obszary.

Każda kamera w grupie dostaje `duplicate_mask` z własną ścieżką `file`
i wspólną listą `camera_ids`. Gdy powiela się także kadr, główny status
`duplicate_frame` zostaje, a obiekt maski trafia do pola `duplicate_mask`.
Stderr podaje ID i ścieżki każdej grupy, a CLI zwraca kod 2. Kolizja oznacza
niejednoznaczność obu masek. Poprawne niezależne pomiary, statusy wadliwych
wejść i tryb zwykły zachowują dotychczasowe działanie.

## Aneks B-858 · struktura PNG żywopłotu

W `scripts/hedge-metrics.py --strict` wspólny walidator `validate_png_chunks`
sprawdza kadr i maskę przed dekodowaniem. Brak końcowego IEND lub błędna suma
kontrolna bloku PNG oznacza `invalid_image` z rolą, nazwą pliku i przyczyną.
Skrypt pomija wadliwą parę, zachowuje wyniki poprawnych par i zwraca kod 2.
Tryb zwykły nadal odczytuje obrazy bez tej kontroli struktury.

## Aneks B-860 · struktura PNG w porównaniu N-2

W `scripts/dark-accents.py --compare` wspólny `validate_png_chunks` sprawdza
każdy kwalifikujący się plik przed dekodowaniem. Brak końcowego IEND lub
niezgodne CRC wykluczają kadr z pomiaru. Stderr i `sets[].errors` podają ID
kamery i przyczynę. Zestaw ma stan `partial`, porównanie `incomplete`, a CLI
zapisuje pomiary poprawnych kadrów i zwraca kod 2. Tryb bez `--compare`
zachowuje dotychczasowe zasady odczytu.

## Aneks B-867 · statyczny PNG w odbiorze N-2 i N-4

Wspólny walidator odrzuca każdy blok animacji APNG (`acTL`, `fcTL`, `fdAT`).
Dotyczy to również APNG z osobnym obrazem domyślnym i jedną klatką animacji.
W N-2 z `--compare` odrzucony kadr trafia do `sets[].errors` z ID kamery
i przyczyną. Katalog zestawu i ID wyznaczają plik `<camera_id>.png`.
W N-4 z `--strict` JSON zapisuje pod ID kamery status `invalid_image`, rolę,
nazwę pliku i przyczynę. Oba polecenia zachowują poprawne pomiary i zwracają
kod 2. Tryby zwykłe nadal odczytują obraz pod indeksem 0.

## Aneks B-870 · odcisk między głębiami RGB

Wspólny odcisk natywnego RGB uznaje RGB8 i RGB16 za ten sam kadr, gdy wymiary
są zgodne, a każda próbka RGB16 jest dokładnym rozwinięciem próbki RGB8
przez mnożenie przez 257. Pozostałe kadry RGB16 są porównywane z pełną
precyzją próbek. Pełna alfa nie wpływa na odcisk. Reguła obowiązuje
w porównaniach N-2 (B-893), w pomiarach żywopłotu, kontrastu oznakowania
i asfaltu oraz w planszach audytu mapy. Kontrola krycia poprzedza porównanie
w tych trybach. N-2 nadal przelicza metryki na RGB8.

## Aneks B-871 · kompletność danych obrazu PNG

Wspólny walidator sprawdza jeden strumień zlib w kolejnych blokach IDAT.
Wymaga końca strumienia z poprawną sumą Adler-32 i liczby rozpakowanych
bajtów zgodnej z IHDR, łącznie z bajtami filtrów i przejściami Adam7.
Odczyt i dekompresja pracują na porcjach do 64 KiB. Walidator toleruje
końcowe wypełnienie w tym samym bloku IDAT, w którym kończy się strumień.
Przy błędzie strumienia N-2 zapisuje przyczynę IDAT i ID kamery
w `sets[].errors`, zachowuje poprawne pomiary i zwraca kod 2.

## Aneks B-875 · nieznane bloki krytyczne PNG

Wspólny walidator statycznych PNG odrzuca blok z wielką pierwszą literą typu,
jeśli typ nie należy do `IHDR`, `PLTE`, `IDAT` lub `IEND`. Diagnostyka podaje
nazwę odrzuconego typu. Nieznane bloki pomocnicze nadal przechodzą kontrolę
struktury i CRC. W N-2 z `--compare` odrzucony kadr trafia do `sets[].errors`
pod ID kamery, a pomiary zdrowych kadrów pozostają w raporcie.

## Aneks B-886 · jednokrotny blok palety PNG

Wspólny walidator statycznych PNG odrzuca drugi blok `PLTE` również przy
identycznej zawartości lub po danych `IDAT`. Porównanie N-2 podaje ID kamery
i przyczynę w JSON oraz na stderr. Raport zachowuje pomiary poprawnych kadrów,
oznacza porównanie jako `incomplete` i polecenie zwraca kod 2.

## Aneks B-896 · rozmiar palety PNG

Wspólny walidator po sprawdzeniu CRC wymaga od 1 do 256 pełnych wpisów RGB
w bloku `PLTE`. Dla obrazów indeksowanych limit wynika też z głębi bitowej
`IHDR`. Krótsza paleta jest dozwolona. W porównaniu N-2 odrzucony kadr
trafia do `sets[].errors` z ID kamery i przyczyną. CLI zgłasza błąd na
stderr, zapisuje świeży raport `incomplete` z metrykami zdrowych kadrów
i zwraca kod 2. [Specyfikacja PNG §11.2.2](https://www.w3.org/TR/png-3/#11PLTE)

## Aneks B-899 · indeksy obrazu PNG

Wspólny walidator sprawdza próbki obrazu indeksowanego, gdy paleta ma mniej
wpisów, niż dopuszcza głębia bitowa. Odwraca filtry w każdym przebiegu Adam7
i pomija bity dopełnienia podczas porównywania próbek z liczbą wpisów
`PLTE`. Indeks równy liczbie wpisów lub większy powoduje odrzucenie kadru.
W N-2 identyfikator kamery, indeks i rozmiar palety trafiają do JSON i na
stderr. Porównanie ma stan `incomplete` i kod 2 oraz zachowuje metryki
pozostałych kadrów. [Specyfikacja PNG §11.2.2](https://www.w3.org/TR/png-3/#11PLTE)

## Aneks B-903 · zrzuty lusterek w N-2

Pomiar pojedynczy i `--compare` pomijają przed otwarciem pliku dokładne
nazwy `mirror_L.png` oraz `mirror_R.png` bez względu na wielkość liter,
zgodnie z licznikiem głównych kadrów Visual QA. Katalog z samymi zrzutami
ma `n=0`. Zestaw pusty po filtracji oznacza w porównaniu `incomplete`
i kod 2.

## Aneks B-924 · dane przezroczystości PNG

Wspólny walidator wymaga bloku `tRNS` o długości 2 bajtów dla skali szarości
i 6 bajtów dla RGB. Dla obrazu indeksowanego ogranicza liczbę wartości alfa
do liczby wpisów `PLTE`. Brakujące wartości oznaczają pełne krycie zgodnie
ze specyfikacją. Obrazy z własnym kanałem alfa wykluczają `tRNS`.
[Specyfikacja PNG §11.3.1.1](https://www.w3.org/TR/png-3/#11tRNS)

W N-2 z `--compare` błąd formatu trafia do `sets[].errors` i na stderr
z ID kamery i przyczyną. Porównanie ma stan `incomplete` i zwraca kod 2.
Raport zawiera pomiary poprawnych kadrów, a poprawne strukturalnie pliki
podlegają kontroli krycia według B-715.

## Aneks B-940 · paleta w obrazach w skali szarości

Wspólny walidator odrzuca blok `PLTE` dla typów koloru 0 i 4
we wszystkich głębiach dopuszczonych przez `IHDR`. CRC bloku jest
sprawdzane przed regułą typu koloru. W porównaniu N-2 odrzucony kadr
trafia do `sets[].errors` i na stderr z ID kamery oraz przyczyną.
Raport zawiera metryki zdrowych kadrów i stan `incomplete`, a CLI
zwraca kod 2. [Specyfikacja PNG §11.2.2](https://www.w3.org/TR/png-3/#11PLTE)

## Aneks B-978 · klucz przezroczystości w skali szarości

Dla 1-, 2- i 4-bitowego PNG w skali szarości wspólny odczyt krycia
zachowuje w kluczu `tRNS` tyle najmłodszych bitów, ile wskazuje `IHDR`.
Dla próbek G2 i G4 klucz jest następnie skalowany do tej samej wartości L8,
którą Pillow zwraca dla odpowiadającej próbki. G1 porównuje wartości 0 i 1.
Trafienie odrzuca kadr w N-2 zgodnie z B-715. Przy kluczu bez trafień
N-2 mierzy kadr w zwykłym trybie. [Specyfikacja PNG §11.3.1.1](https://www.w3.org/TR/png-3/#11tRNS)
