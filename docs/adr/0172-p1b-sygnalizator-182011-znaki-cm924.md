# ADR 0172 — P1 bramki 3 (b): sygnalizator 182011 na Rondzie Putry, skupisko znaków na wyspie EC (cm92458760), P2 filary

Status: ACCEPTED (2026-11-13, s20) — visual-critic SCAL warunkowo (`docs/reports/REVIEW-2026-11-13-s20-0172.md`), warunki spełnione w tym ADR; świat przebudowuje lider w integracji.
Źródło: `docs/reports/visual/REVIEW-2026-11-13-s17-0161.md` (P1: 182011 „jeden sygnalizator na wysięgniku vs 3–4,
kamera ~1 pas w lewo”; cm92458760 „brak skupiska znaków frontem — D-6, tablica ulicy, C-”; P2: filary/głowice
musztardowe, kapa 494288).

## 1. Decyzja właściciela 2026-11-13 (przekazana przez lidera)

**Świat odwzorowuje stan z ortofoto GUGiK 2024, nie ze zdjęcia Mapillary 182011943700132 (gpsmapper, 2019).**
Zdjęcie z 2019 r. pokazuje układ sprzed przebudowy (dwa maszty z krótkimi wysięgnikami); na ortofoto 2024 stoi
jeden maszt z łukowym wysięgnikiem ~8,8 m (2 głowice na wysięgniku + 1 na maszcie) i osobny słupek na wysepce
żwirowej. Para SBS 182011 pozostaje więc z jawną różnicą epok (liczba masztów), co zapisano w `pose_reason`.

## 2. Ustalenia (zmierzone na ortofoto 0,08 m, WMS ORTO HighResolution; wycinki w `artifacts/p1b-0172/td/`)

- **182011** (`hr_182arm.png`): stopa masztu E −532,5 N 37,9; koniec wysięgnika E −540,5 N 41,7 → 8,8 m, azymut 295°;
  cień wysięgnika niesie dwie plamy głowic odległe o 2,8 m (E −541,5 N 45,3 i E −543,5 N 47,3); słupek na wysepce
  E −545 N 40 (cień prosty, bez wysięgnika). Dokładność ±0,3 m; wychylenie szczytu od nadiru nieskorygowane.
- **Wyspa EC** (`hr_cm924z.png`, 118 px/m): cienie biegną na NNW, ~1,1 m cienia na 1 m wysokości (z tarczy D-6).
  Stopy słupków = początek cienia: A-7 + C-12 E 540,13 N −743,7 (dwie tarcze 2,4 / 3,2 m nad ziemią); D-6
  E 537,16 N −745,26; słup latarni E 539,7 N −742,6 (pochylony obraz 3,8 m, jedna oprawa) z turkusową tablicą
  ulicy ~1,2 m na południe; tablica pasów ruchu — prostokątny cień 0,7 × 1,5 m, stopa wyliczona z wysokości środka
  tarczy 2,8 m: E 538,95 N −742,85 (±0,5 m, mniej pewne niż słupki pojedyncze).
- Generowana wyspa rozdzielająca (trawnik w krawężniku) pokrywa się z rzeczywistą do ~1 m, więc punkty z ortofoto
  leżą na niej bez przesunięć (QA `snapped_m`, §4).

## 3. Decyzja

1. `standards.SIGNAL_MAST_ARMS = {signal_mast: 6.0, signal_mast_9m: 8.8}`; `props.build_all` buduje oba prototypy
   tym samym `signal_pole` (bez nowego materiału).
2. `gate3_landmarks` — `kind: gate3_signal`: `arm_m` (wybór prototypu), `arm_heads_m: [..]` (głowice na wysięgniku,
   domyślnie `[5.0]`), `pole_head` (domyślnie true). Zła długość / głowica poza wysięgnikiem → `stale` w QA, nigdy
   po cichu.
3. `gate3_sign`: nowe lica `F-10-ls` (tablica „w lewo | prosto”, 0,80 × 0,80 m zmierzone na zdjęciu — §4, dwa słupki)
   i `C-12` (dysk 0,60 m WORKING_VALUE, rysunek `signs.c12`); pole `photo: ["commons:<id>"]` jako proweniencja
   obok `mapillary`.
4. Nowy `kind: gate3_lamp` — pojedynczy słup oświetleniowy z istniejącego prototypu `lamp_*` w zmierzonym punkcie
   (reguła latarni nie stawia słupów na wyspach rozdzielających).
5. `overrides.yaml`: `putry-ring-s-approach-signal-mast` → `arm_m 8.8`, `arm_heads_m [5.5, 8.3]`, azymut 295;
   blok `ec-island-*` (F-10-ls, A-7 + C-12, D-6, latarnia `lamp_10m`, tablica „ul. Bitwy Białostockiej”).
   Stopy z ortofoto; **wysokości, rozmiar F-10 i obroty tarcz ze zdjęcia cm92458760** (poza resekowana, §4) —
   wysokości 2,4 / 3,2 m odczytane z cieni na ortofoto (§2) okazały się o ~0,6 m za niskie.
6. P2 filary: `viaduct_underdeck.json` `pier_paint.color_linear` × 0,7 (ten sam odcień) → 0,102 / 0,092 / 0,055.
7. P2 kapa (494288): **bez zmiany.** Albedo już × 0,62 (ADR 0161); pozostała różnica to oświetlenie (zdjęcie pod
   słońce, kapa w cieniu ekranu, render w słońcu) — dalsze ściemnianie albedo byłoby wypalonym cieniem.

Uproszczenia jawne (WORKING_VALUE): D-6 zamiast D-6b z tabliczką; tablica ulicy na własnym słupku 0,65 m od latarni
(w rzeczywistości na wysięgniku z latarni); wysokość latarni 10 m i kierunek wysięgnika; głowice 1,5 m na wschód od
rzeczywistych (generowany maszt stoi 2,2 m na wschód — jezdnia generowana jest szersza, ADR 0161).

## 4. Walidacja (r5, 2026-11-13, s19)

Przebieg: r1–r3 (s18) → r4, r5 (s19); każda runda = `build_world` + import + pary SBS Low + kamery kontrolne
Low/High + EditMode. Narzędzia i logi: `artifacts/p1b-0172/{tools,logs}`.

**Poza cm92458760 (pewność B)** — resekcja 4-parametrowa na latarni, słupkach A-7 i D-6 oraz obu kominach EC:
E 533,9 N −737,1, kurs 134,7°, hfov 67,6°, oko 2,1 m; reszty ≤ 0,6°. Ogniskowa 2868 px (3840 px), horyzont
y = 1137 px ze stopy latarni (8,0 m wg ortofoto); kontrola niezależna: stopa słupka A-7 → 9,37 m wobec 9,07 m
z ortofoto (+3 %).

**Pomiary na zdjęciu przy tej pozie** (kadry w równej skali: `artifacts/p1b-0172/cmp/`):

| obiekt | zdjęcie | r3 | r5 |
|---|---|---|---|
| F-10 wysokość tablicy | 338 px na 6,75 m → 0,80 m (±0,05) | 1,20 m | 0,80 m |
| F-10 szerokość w kadrze | 0,42 m | ~0,3 m | 0,40 m (obrót 200° → 190°) |
| F-10 dolna krawędź | 2,26 m | 2,2 m | 2,2 m |
| C-12 (tarcza) | 2,58–3,27 m | 2,1–2,7 m | 2,7–3,3 m |
| A-7 (trójkąt) | 3,56–4,18 m | 2,75–3,53 m | 3,35–4,13 m |
| tablica ulicy, dolna krawędź | 3,11 m | 3,3 m | 3,1 m |

Pozostałe różnice, jawne: trójkąt A-7 0,9 m (grupa średnia, `standards.SIGN_SIZE`) wobec ~0,72 m na zdjęciu
i odstęp tarcz 5 cm wobec ~0,29 m (stąd dolna krawędź 2,7 zamiast 2,58 m — kompromis na oba lica); słupki F-10
co 0,6 szerokości tablicy (zdjęcie ~0,8); średnica tarczy C-12 0,60 m wobec ~0,69 m z pomiaru (między grupą małą
a średnią — bez zmiany, UNVERIFIED); słup latarni cieńszy (~0,14 m wobec ~0,21 m przy stopie).

**182011** — render r5 obok ortofoto `td/hr_182arm.png`: maszt z łukowym wysięgnikiem, 2 głowice na wysięgniku
+ 1 na maszcie, osobny słupek na wysepce po lewej; jezdnia na całej szerokości kadru. Różnica epok wobec zdjęcia
z 2019 r. (dwa maszty) zamierzona (§1).

**QA danych** (`generated/streetscape_qa.json` → `furniture.gate3_landmarks`): `stale = []`; pięć obiektów wyspy EC
i oba sygnalizatory `snapped_m = 0.0`; `top_m`: F-10 3,05, A-7 + C-12 4,18, D-6 2,85, tablica ulicy 3,40.

**Testy:** `tests/gis/test_p1b_0172.py` 9/9; pytest `tests/gis` 1077 passed, 2 xfailed (r5, 1177 s); EditMode 517/518 (1 pominięty,
Ignored), 0 nieudanych; fidelity exit 0; preflight SBS OK; 42 pary × 2 oświetlenia.

**Budżet Low** (48 kamer kontrolnych, r5 wobec bazy sprzed zmian, `logs/budget-low-r5.txt`): draw calle −6…+11
(maks. `g3a-rondo-bie-approach` 443 → 454), trójkąty −1,95…+1,95 % (`g3a-rondo-bie-approach` +1,42 %,
`g3b-rondo-putry-approach` +0,01 %). Pomiar edytorowy — telefon nie był mierzony w tym zadaniu.

**Pary do oceny `visual-critic`:** `artifacts/p1b-0172/sbs-r5/pairs/Low-{overcast,clear}/sbs-g3-a-cm92458760.jpg`,
`.../sbs-g3-b-182011943700132.jpg`, kadry `artifacts/p1b-0172/cmp/cm92458760-cluster-r{3,4,5}-*.jpg`.

## 5. Uwaga do par SBS 182011
Zdjęcie referencyjne w parze `sbs-g3-b-182011943700132.jpg` pochodzi z **2019**; stan z ortofoto **2024** (decyzja właściciela 13.11) to jeden maszt z łukowym wysięgnikiem (2 głowice na wysięgniku + 1 na maszcie) i osobny słupek. Różnica wobec zdjęcia jest zamierzona, nie jest błędem modelu.

## 6. Ustalenia recenzji s20
- P1: nawierzchnia azylu cm924 — szara kostka kwadratowa z widocznym kafelkowaniem; na zdjęciu czerwono-brązowa kostka prostokątna.
- P1: wyspa ~1–2 m za szeroka w stronę kamery; brak przedniego krawężnika i pasa asfaltu w prawym dolnym rogu kadru.
- P1: po lewej goły słup ze znakiem bokiem do kamery; na zdjęciu latarnia dwuramienna z D-3 i D-6 frontem; brak latarń dwuramiennych wzdłuż wjazdu.
- P1: 182011 — brak strzałek na pasach i linii zatrzymania; ekran akustyczny czarny zamiast przezroczystego.
- P2: A-7 za duży (0,9 vs ~0,72 m); C-12 widziany od tyłu = kod UNVERIFIED; D-6 zamiast D-6b i ~30 % za mały; tablica ulicy na własnym słupku (5 pionów zamiast 4); latarnia na cokole; tyły tarcz bez ramy/obejm; rabata jak murek z cegły; spód wiaduktu prawie czarny.

## 7. B-020 · nawierzchnia i obrys azylu EC

`ec-refuge-roadbed` wypełnia dawną lukę między jezdniami asfaltem. `ec-refuge` korzysta z istniejącego generatora
`traffic_island` (ADR 0077) i odtwarza mniejszą wyspę z nowym krawężnikiem oraz kolizją `collision_paving`.
`sidewalk_paving_red` korzysta z prostokątnego skanu w wiązaniu cegiełkowym `paving_20x10_tint` (ADR 0237).
Na skrzyżowaniu występuje boczna rozbieżność przebiegu jezdni względem ortofoto GUGiK 2024. Obrys dopasowano do
generowanych jezdni i kotwic tablic z §3 (WORKING_VALUE). Latarnię osadza ten sam mechanizm wyspy co sygnalizatory.
Odbiór High po regeneracji `bialystok-industrial-c` pozostaje otwarty. Latarnie dwuramienne i lica D-3/D-6 z §6
pozostają osobnym zakresem.

## 8. B-021 · oznakowanie i ekran akustyczny przy Rondzie Putry

Na północnym podejściu `w257367428` trzy strzałki P-8 i linia zatrzymania P-14 uzupełniają układ sygnalizatorów.
Strefa szklenia BDOT10k 42E7 i 42E9 używa `noise_glass` nad ciemnym pasem `noise_panel_dark`. Dotychczasowe
strefy mają pierwszeństwo na odcinkach wspólnych. W modelu generatora przybyło 125 trójkątów farby i 41,6 m szklenia.
Położenie części strzałek i wysokość ciemnego pasa (1,6 m) to `WORKING_VALUE`. Odbiór Unity High pozostaje otwarty.

## 9. Aktualizacja B-022 — wyposażenie wyspy EC

- Tarcza A-7 ma bok 0,72 m, tarcza okrągła średnicę 0,69 m, a odstęp między nimi 0,29 m według oszacowań z §4. Wymiary zapisano przy częściach tego jednego zestawu. Obie tarcze mają zawinięte brzegi i uchwyty w tym samym materiale. Lico C-12 pozostaje hipotezą `UNVERIFIED` widoczną w raporcie generatora.
- Zestaw D-6b ma piktogramy rowerzysty i pieszego wg rys. 5.2.6.3 oraz niebieski panel przy dolnej krawędzi, jak na cm92458760. Bok 0,60 m, wysokość panelu 0,10 m i azymut lica 15° są `WORKING_VALUE`. Korekta azymutu daje szerokość 47 px w renderze offline 960 px wobec 36 px przed zmianą i ok. 48 px na zdjęciu. Zawartość i działanie panelu są `UNVERIFIED`. [Dz.U. 2019 poz. 2311, załącznik 1](https://isap.sejm.gov.pl/isap.nsf/download.xsp/WDU20190002311/O/D20192311-c1.pdf#page=198)
- Tablica ulicy używa punktu posadowienia latarni także po korekcie położenia. Dwa ramiona wychodzą z osi słupa, a zewnętrzna krawędź tablicy jest 1,20 m od osi (`WORKING_VALUE` wg §2 i opisu pozy). Słup Ø0,21 m przy stopie wchodzi bezpośrednio w kostkę. Średnicę przyjęto wg oszacowania z §4. Wysokość i kierunek wysięgnika oprawy nadal są `WORKING_VALUE`.

## 10. B-020 · spasowanie azylu EC z jezdniami i latarnie Y

- Obrys azylu przerysowano z GUGiK ORTO HighResolution w układzie EPSG:2180. Profile szerokości i przesunięcia osi dwóch krótkich odcinków `w177903961` i `w177903962` dopasowują jezdnie przy P-10/P-11 i przechodzą w istniejące skrzyżowania. Przejścia do geometrii sąsiedniej mają status `WORKING_VALUE`. Wypełnienie asfaltowe korzysta z istniejącego generatora `paved_gore`.
- `traffic_island.kerb_drop` definiuje pas obniżenia po obu stronach wyspy i na dwóch zewnętrznych dojściach oraz dwa przejścia wysokości. Siatki krawężnika, bruku i ich kolizji na azylu mają wierzchołki na załamaniach profilu. Krawężniki na wstęgach i łukach skrzyżowań próbkują obniżenie na swoich stacjach. Odczyt ortofoto wyznacza pas P-10/P-11. Wysokość 0,02 m pochodzi z reguły ADR 0237, długość najazdu 1 m jest `WORKING_VALUE`, a wysokość krawężnika w terenie ma status `UNVERIFIED`.
- Trzy stopy latarni przy południowej stronie jezdni wzdłuż wiaduktu odczytano na ortofoto z cieni i obrazu słupa. Sylwetka Y i lica D-3/D-6 pochodzą z cm92458760 (Rakoon, CC BY 3.0). Generator wykorzystuje prototyp `lamp_double_10m` i usuwa pobliskie lampy regułowe. Na pierwszym słupie zestaw D-3/D-6 jest zamocowany z przodu osi. Wysokość, kierunek ramion i wysokość znaków mają status `WORKING_VALUE`. Zestaw na azylu, w tym D-6b oraz tablica ulicy na pojedynczym słupie, zachowuje geometrię B-022.
- Pierwszy render ujawnił asfalt przebijający przez kostkę przy obniżeniu. Generator przycina siatkę i kolizję asfaltu do obrysu, z 2 cm zakładki pod krawężnikiem. We wschodnim przejeździe `paint_clear` usuwa generowane trójkąty P-13 nachodzące na P-11 według nakładki ortofoto.
- Do ponownego wygenerowania po integracji są chunki `6_6` i `6_7` w C wraz z instancjami, kolizją i raportami. Odbiór dotyczy kamery `sbs-g3-a-cm92458760` w Unity High clear i overcast.

## 11. B-022 · rabata i spód wiaduktu

- Rabaty Bieżeństwa, w tym EC1, korzystają z zaokrąglonego przekroju berberysu, cofniętego rdzenia oraz osobnych kart liści i pędów (ADR 0049). Korekta palety i ścieżki URP Lit z `877103cb3` obejmuje te same materiały.
- Konfiguracja Putry wybiera `bridge_soffit_putry` dla części konstrukcji ADR 0105, które używały `bridge_soffit`. Wariant korzysta z istniejącego betonu `concrete_precast`. Shader stosuje odbicie od gruntu z ADR 0144 zależnie od normalnej, z liniowym współczynnikiem `[0.30, 0.29, 0.27]` (`WORKING_VALUE` dla mieszanego podłoża asfaltowo-żwirowego) i bez powtórnego tłumienia składowej od dołu przez `sky_occ`. Siatki, UV i kolizja są identyczne.
- Odbiór po ponownym eksporcie C: Unity High clear i overcast na `sbs-g3-b-182011943700132` i `sbs-g3-a-cm92458760`. Ocenić detal betonu w zestawieniu z jezdnią i bokiem pomostu oraz sprawdzić farbę B-021 i mocowania B-022.
