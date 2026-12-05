# ADR 0033 — Battered grass / yard skirts, QA "vertical terrain wall > 0.15 m", worn marking paint (world v3.5)

Status: Accepted (world-builder), 2026-11-10. Extends ADR 0022 §5 (terrain under grass strips). Road cross-section
(carriageway, kerbs, footprint) and the longitudinal profile / route corridor of ADR 0018 are unchanged.

## Context
Fresh editor frames (main import of 2026-11-09 23:47, `WorldC_High`, overcast) after v3.3/v3.4:
- r4 W-H5 still open: `driver-andersa-to-putry` x 1370–1900, y 640–923 shows the grass verge's vertical flange as a
  green wall above lower terrain. Cause: the verge skirt is vertical (0.5 m) and the 1 m terrain grid keeps the
  footprint nodes next to hard surfaces 0.35 m under the road (ADR 0022 §5 relaxes only nodes ≥ 2 nodes away), so the
  terrain triangle crossing the verge edge sits 0.15–0.3 m below it.
- r4 W-H6 partly open: PBR asphalt has cracks / wheel paths / patches (v3.3), but `marking_white` was linear 0.72
  (sRGB ≈ 0.87): lines read as fresh paint.
- r4 W-H1 partly open: yard has behaton, stall lines, gullies, tyre scrub (v3.3); halls have a plinth and sandwich
  panels, but no streaks under the parapet. Not addressed here (see Consequences).

## Decisions
1. The outer vertical skirt of a `verge_grass` profile segment (urban verge, rural ditch back, rural median) is
   battered outward at 1 : `EMBANKMENT_SLOPE` (1.5) over its depth (0.5 m → 0.75 m). Non-edged yard flanges
   (concrete / asphalt, 0.30 m) are battered the same way. Skirts are not rasterised, so the terrain conform and the
   footprint are unchanged; where terrain is higher the skirt is simply buried.
2. QA `terrain_mesh.conform.terrain_walls`: every vertex of a steep (|n.z| < 0.26) face in the road / paved layers,
   kerbs, edgings and bridges excluded, must stand ≤ 0.15 m above the conformed terrain (bilinear on the 1 m grid).
   Written to `Data/Regions/<id>/generated/terrain_walls_qa.json`; test `tests/gis/test_terrain_walls.py`.
3. `marking_white` albedo linear 0.60 / 0.60 / 0.57, roughness 0.65 (worn road paint; WORKING_VALUE until a
   calibrated photo of a Białystok line is measured).

## Result (tile C, build of 2026-11-10)
`terrain_walls_qa.json`: 179 vertices > 0.15 m (max 1.44 m, p99 0.73 m), the 12 worst all on junction-patch skirts (`j:<node>`);
the per-source split beyond the worst 12 is not recorded yet. The test passes for verges / yards and xfails on the junction remainder.

## Addendum (v3.5.1): the actual Andersa wall
The battered skirt did not change the `driver-andersa-to-putry` frame. A ray cast of the pixel band against the
generated GLBs hit `road / verge_grass` with normal (−0.50, −0.61, 0.61): a 52° grass face, not a skirt and not the
terrain. Two causes in the rural ditch profile:
4. Inside a curve `_emit_strip` squeezes the side profile horizontally (fold protection) but kept the depths, so the
   0.6 m ditch steepened from 1:1.5 to ~1:0.8. Rural / rural-median stations now scale their depths with the same
   factor (shallower ditch, slopes kept); the bottom skirt keeps its full depth.
5. The ditch back slope used a run of `(d + z1)·1.5` with `z1 < 0` (rise `d − z1`): 1:1.2 everywhere. Now
   `(d − z1)·1.5`; the rural side profile is ~0.2 m wider (cross-section width only; carriageway, kerbs and the
   ADR 0018 longitudinal profile / route corridor unchanged).
6. The QA also flags grass / gravel faces steeper than ~1:1.33 with > 0.15 m height (`steep_grass`), and no longer
   counts skirt vertices whose 4 surrounding nodes are covered by other ground surfaces (buried skirts).
   The test is a ratchet: per-category counts may not rise above the last build (103 points on 2026-11-10:
   85 junction skirts, 10 yard skirts, 8 steep verge faces) and no new category may appear. Target 0.

## Consequences
- Verge skirt triangles count is unchanged (same strip, moved vertices); GPU cost on Low: zero extra samples and
  draws, a few % more skirt overdraw where it is visible (estimate, UNVERIFIED on the A16).
- Open: streaks under hall parapets and sectional door frames / bumpers at the player's start frame (W-H1 remainder),
  6×6 m concrete slabs only where BDOT10k says `beton` (Kwadrat Park yard is block paving in BDOT10k).

## Addendum (v3.5.2): junction "walls" were slivers; poles seated on the mesh surface
7. Plan-area log (`terrain_walls_qa.json` -> `skirt_area`: per source exposed face m², horizontal run, max h). 84 of the
   85 junction points (`j:<node>`) came from Delaunay fill triangles whose 3 vertices lie on one gutter line: 12-266 m
   runs, 1-3 cm wide, hidden under the kerb face. A face thinner than the threshold (2·area / longest edge < 0.15 m)
   cannot show a wall taller than 0.15 m, so the QA skips it (`thin_steep_faces_skipped`, 130 faces on 2026-11-10).
   The same rule removed 5 yard-edge points (8 -> 3 concrete). Ratchet 103 -> 14: 1 junction, 6 yard skirts,
   8 steep verge faces. Open: `j:n1847044961` (Rondo Putry, e -578 n 85): a 23 m fill triangle 0.16 m thick along a
   gutter with a vertical curve (a 0.14 m fin / dip at the kerb); an inner point ring for the Delaunay fill did not
   remove it and was reverted (route patch tessellation unchanged).
8. Ground-standing poles (lamps, signal poles / masts, sign posts, power poles) are seated on the exact top of the
   generated ground meshes (road + paved layers: carriageway, kerb top, island top, apron, footway, verge, yard;
   `streetscape.furniture.SurfaceTop`) instead of the 1 m raster, lowest of the centre + 4 footing points at the
   family's footing radius (lamp 0.25 m, sign post 0.04 m), the axis at most 0.40 m below the centre surface
   (`SEAT_MAX_BURY`, WORKING_VALUE), never above the collision surface there (or the terrain collider where only a
   visual verge ribbon covers the point). Footing steps > 5 cm are logged (`streetscape_qa.json` -> `pole_footing_steps`).
   The sign post prototype embeds 0.1 instead of 0.3 of its unit height: instances scale z by the post height
   (`sz` 3-5), so the old embed put the bottom 1.1-1.5 m under the base and the audit read the A-7 / C-12 / E-1 posts at
   the Bieżeństwa and Putry approaches as buried 0.85 m.
9. The gate 3 audit counts kerb colliders (`col_concrete_kerb`) as ground: kerb and raised island tops are what a
   C-9 post on a splitter island or a lamp behind the kerb stands on. Offenders are listed up to 6 per prototype
   (the 60 largest were all plates / signal heads exempt by design, hiding the lamps).

## Dopisek po fali 18 (S25): obrzeża DDR

Na kaflu `bialystok-industrial-c` raport wskazał 114 punktów prawie pionowych trawiastych obrzeży DDR i 76 stromych
trójkątów trawy. Skrócenie stopy skarpy przez sąsiednie nawierzchnie, granicę kafla lub krzywiznę obrzeża mogło
pozostawić pierwotny spadek na bardzo małej szerokości. Zmierzona rozpiętość pionowa najgorszego trójkąta to 2,161 m.

Skarpka DDR powstaje, jeśli oba trójkąty odcinka mają normalną skierowaną w górę o składowej pionowej ≥ 0,80
(maks. 36,87°) i rozpiętość pionową ≤ 1,0 m na trójkąt (`WORKING_VALUE`). Gdy odcinek przekracza któryś próg,
lico oporowe z istniejącego materiału `retaining_wall` sięga od spodu obrzeża do gruntu bezpośrednio pod nim, z
dotychczasowym zapasem zagłębienia 0,06 m. Trójkąt zamyka styk lica ze skarpką przy zmianie typu podparcia.
Funkcja `terrain_walls` wykazuje tylko jawnie oznakowane lica DDR w `cycle_retaining` (liczba trójkątów i
maksymalna rozpiętość pionowa). Ratchet dla ścian terenu zachowuje progi z decyzji 6.

Stopa lica uwzględnia też teren między stacjami uproszczonego obrzeża. Generator sprawdza przecięcia odcinka
z krawędziami siatki 1 m i obiema możliwymi przekątnymi terenu Fine. Maksymalnym niedoborem zagłębienia obniża
stopę na obu końcach odcinka, zachowując wspólne wierzchołki sąsiednich lic i dotychczasową liczbę trójkątów.

## Dopisek DW669 po fali 19

Próbki z kadrów `route-s1834`, `route-s1427`, `route-s0525` i `route-s0875` trafiają odpowiednio
w strome trójkąty chodnika, lica murów z OSM oraz w teren sięgający przed lico. Korekta wykopu działa na
źródłach wskazanych w `overrides.yaml` przez `kind: road_cutting`.

- Chodnik i DDR korzystają ze wspólnej ograniczonej wysokościowo siatki 1 m. Nawierzchnia i jej kolizja
  są dzielone wzdłuż krawędzi i przekątnych siatki, a obrzeże korzysta z tych samych wysokości. Limit
  0,5 m na metr w każdej osi daje maksymalny kąt 35,27° na płaszczyznach tej siatki (`WORKING_VALUE`).
- U stopy muru teren jest obniżany do ciągłej ławy wyprowadzonej z niższej strony wykopu. Ograniczona
  obwiednia wysokości przechodzi w NMT, zachowując węzły nawierzchni, zabudowy i pomostów.
- Lica używają betonu `retaining_wall_cast` z ADR 0338 z UV0 w metrach i UV1 dla zacieków. Na stromych
  fasetach terenu shader miesza trzy rzuty albedo w metrach, ważone normalną fasety.

## Dopisek po fali 19 (S25): lokalne korekty łat terenu

NMT pod S8 zachował strome ślady przebiegu powierzchni przy przyczółkach, a przy rondzie w s8-12 sam zawierał uskok
pola. W tych miejscach i przy DDR w Bacieczkach `kind: terrain_grade` określa obrys pełnej korekty w lokalnym E/N,
`sigma_m` filtru Gaussa i `feather_m` strefy wygaszenia smoothstep. Parametry mają status WORKING_VALUE. Maska drogi,
pavingu, budynków i ramp oporowych zachowuje rzędne. Wygaszenie przy tej masce chroni otoczenie krawędzi. W pasie
pod pomostem obowiązuje dotychczasowe ograniczenie do spodu konstrukcji. Opcjonalne `paving: true` wygładza też
siatkę wysokości dla osobnych nawierzchni w obrysie, przed dopasowaniem terenu do nich. Klasy i geometria granic upraw
pochodzą dalej z istniejącej mozaiki.

Ruralny zjazd przez pobocze kontroluje zapadnięcia względem profilu pomiędzy rzędną pobocza przy jezdni a siatką
wysokości płyty za poboczem. Obrzeże używa stacji z brzegu trójkątów kostki i kończy się przed jezdnią oraz na styku z
płytą. Dno obrzeża dochodzi do widocznego terenu. Wolny terminal W-beam ma płynne przejście w profil belki,
z korektą wysokości gruntu z próbki u jego końca (ADR 0159).

## DW669 po odbiorze build12-redo2

W wykopie obecne są dwa poziomy nawierzchni w tym samym rzucie. Na Wiadukcie
płyty `j:n2374659946` i `j:n2374659926` przykrywają dolną jezdnię. Raster
maksymalnej wysokości wytwarzał grunt na rzędnej górnej płyty. Wzdłuż skarpy
maska nawierzchni utrwalała wysokie węzły obok ławy, a wycięcie muru w rzucie
pomijało odcinki znajdujące się pod jezdnią górną.

Pas mapowanych murów w `road_cutting` korzysta z najniższej jezdni w oczkach
siatki, zgodnie z regułą podłogi z ADR 0321. Obwiednia dochodzi do ławy od
strony wykopu. Za ławą zachowuje grunt pod górną jezdnią, a na skrzyżowaniu
poziomów teren pozostaje pod asfaltem dolnym, także w strefie wygaszenia.
Różnica 0,5 m służąca do odróżnienia poziomów ma status WORKING_VALUE.

Mur z mapy opiera się na końcowym terenie. Pod jezdnią jego oczep i kolizja
kończą się poniżej najniższej płaszczyzny asfaltu na rzucie przęsła. Poręcz
występuje tylko tam, gdzie mieści się pod tym samym ograniczeniem. W ciasnym
przekroju odsłonięte pionowe lico należy do muru, a grunt na dojściu do niego
ma ciągły profil. Obecne użycia trybu obejmują wyłącznie
`dw669-starosielce` i `dw669-wiadukt`.

Końce odcinków OSM z tagiem pomostu służą też do stawiania zastępczych
pełnoszerokich przyczółków. Przekrój GLB wykazał, że część tych brył
przecina dolną jezdnię. W trybie wykopu pomijamy bryłę, jeżeli najniższy
asfalt w jej rzucie jest ponad 2 m poniżej góry przyczółka (WORKING_VALUE)
i spód bryły znajduje się w skrajni drogowej. Raport generatora zapisuje
stacje odrzuconych przyczółków.

Punkt próbkowania korony muru sięga do 4 m od lica (WORKING_VALUE) w obszarze,
gdzie pierwszy pomiar trafia w ścianę wykopu poniżej górnego tarasu. Jeśli
rozszerzona dolna nawierzchnia przycina oczep krótkiego odcinka, generator
próbuje odsunąć odcinek ku stronie górnego tarasu o 0,25–0,75 m
(WORKING_VALUE). Dolna jezdnia zachowuje prześwit, a po zmianie położenia
sprawdzane są od nowa kolizje oczepu i poręczy z nawierzchniami.

Północny przekrój Starosielc poza mapowanymi murami jest otwartym
przejazdem z `layer=-1`. Dostaje obniżenie pod dolną nawierzchnią i
wygaszenie na poboczu. Prawdziwe tunele z `tunnel=yes` pozostają w ADR 0211.
Jasną listwę w kadrze chase rysował chodnik z OSM 720375890. Ścieżka ma
`bridge=yes`, a jej chodnik i DDR były osadzane na gruncie w wykopie.
Oznaczone pomosty pieszo-rowerowe nad taką dolną jezdnią są wydzielone
z powierzchni gruntowych. Płyta, chodnik i DDR łączą podejścia, na brzegu
płyty stoją poręcze. Zasięg próbki podejścia 2 m i grubość płyty 0,30 m
są wartościami WORKING_VALUE.

Wierzchołki pobocza górnego poziomu trafiają czasem w tolerancję
próbkowania węzłów siatki 1 m. Pierwszy pełny GLB Wiaduktu miał taki punkt
przy E −236,008, N 90,999, około 6,33 m nad obniżonym węzłem. Przy
wczytaniu mogło to podnieść siatkę. Trójkąty pobocza nad obniżonym
terenem są teraz emitowane z drogą jako własna powierzchnia. Zachowują
geometrię i materiał, a nie zasilają dolnej siatki.

## DW669, iteracja 2 odbioru #12

Pod górnymi nawierzchniami Wiaduktu i południowych Starosielc podłoga obejmuje także pas rozdziału i pobocza.
Obrys `portals[].polygon_en` określa zakres pełnego obniżenia, a
`lower_osm_ways` wybiera wyłącznie jezdnie dolne jako źródło rzędnych.
W oczkach asfaltu pozostaje dotychczasowe przykrycie gruntem od dołu.
Poza asfaltem podłoga przechodzi od najbliższej dolnej krawędzi do pasa
zieleni, ograniczona przez najniższe trójkąty rzeczywistych poboczy.
Maksymalny wznios 0,30 m oraz wygaszenie na 4 m są wartościami WORKING_VALUE.

Obie strony lica mapowanego muru korzystają przy stopie ze wspólnego
profilu wzdłużnego. Rzędne są interpolowane między stacjami muru,
a dolna jezdnia zachowuje limit podłogi w oczkach asfaltu. Profil
ławy leży 0,25 m poniżej próbki z niższej strony (WORKING_VALUE).
Do ławy dopasowuje się dolne trawiaste pobocze wraz z jego kolizją.
W Starosielcach obrys `bank_joins_en` wydłuża fartuch górnego pobocza
do skarpy, zachowując rzędną korony. Jeśli stopa zachodzi na asfalt dolny,
cofa się do jego obrysu powiększonego o 0,25 m jako zapas
na przebieg wstęgi między stacjami. Zasięg i progi dopasowania są WORKING_VALUE.
Górne obrzeża są wydzielane po wygenerowaniu fartuchów chodnikowych.
W obrysie przejazdu status obrzeża wynika z różnicy do dolnej siatki
również tam, gdzie jej rzędna pozostawała już na dolnym poziomie.
