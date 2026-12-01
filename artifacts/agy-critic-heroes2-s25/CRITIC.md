# Krytyk wizualny hero assetów — runda 2 (`docs/06_GRAFIKA_ANTI_AI_SLOP.md`)

- **Zadanie:** `agy-critic-heroes2-s25` (krytyka wizualna gotowych obrazów; bez uruchamiania Unity i `build_world`, bez zmian w kodzie).
- **Wzorzec:** `artifacts/agy-critic-heroes-s25/CRITIC.md` (runda 1).
- **Ocenione zestawy obrazów (z `C:\Users\matma\Documents\Claude\kamion\artifacts\`):**
  1. **Korycin (kościół, dzwonnica, mur od DK8):** `codex-hero-korycin-s25/unity/after/{clear,overcast}/*.png`, `codex-hero-korycin-s25/blender/after-{clear,overcast}-*.png`, `unity/porownanie-{clear,overcast}.jpg`, `blender/porownanie-{clear,overcast}.jpg`, `unity/referencje-obok.jpg` vs `agy-landmarks-etap456-s25/ref/korycin_kosciol_02..05.jpg`, `ortho_korycin_kosciol_zoom.jpg`.
  2. **Supraśl (monaster i most łukowy DW676):** `codex-hero-suprasl-s25/unity/after/{clear,overcast}/*.png`, `porownanie-{clear,overcast}.png`, `referencje-obok.png` vs `agy-landmarks-etap456-s25/ref/monaster_01..05.jpg`, `suprasl_most_01.jpg`, `ortho_suprasl_{monaster,most}_zoom.jpg`.
  3. **Raduły (weryfikacja poprawek po R1):** `codex-hero-fix-raduly-s25/unity/{before,after}/{clear,overcast}/*.png`, `unity/aftercontext/{clear,overcast}/s8-gis-{e,w}.png`, `porownania/*.jpg` vs `ref-2022.jpg` (`codex-hero-raduly-s25/referencje/`).
  4. **Most DW678 na Narwi, przeprawa DK65 przez Biebrzę, Grajewo (weryfikacja poprawek po R1):** `codex-hero-fix-bridges-s25/{before,after}/{narew,biebrza,grajewo}/{clear,overcast}/*.png`, `*-przed-po.jpg`, `narew-{kabina,przyczolek,rzeka}.jpg`, `biebrza-po-zachod.jpg`, `grajewo-po-plac.jpg` vs `agy-hero-research-s25/ref/{narew,biebrza,grajewo}_*.jpg`, `ortho_narew_zoom.jpg`.
- **Plansze SBS (`≤ 960 px`, render / przed-po | referencja):** `artifacts/agy-critic-heroes2-s25/sbs/{sbs_korycin,sbs_suprasl,sbs_raduly_fix,sbs_narew_fix,sbs_biebrza_fix,sbs_grajewo_fix}.jpg`.

---

## 1. Werdykt zbiorczy (PASS / FAIL) i oceny (1–10)

| Obiekt (kafel) | Status vs R1 | Środowisko renderu | Werdykt | Proporcje | Sylweta | Materiały / PBR | Skala vs droga | Wiarygodność (`docs/06`) | Główne uzasadnienie |
|---|---|---|---|---:|---:|---:|---:|---:|---|
| **Korycin: kościół, dzwonnica, mur** (`dk8-korycin-17`) | Nowy | Unity High PC + Blender EEVEE (wycinek DK8) | **PASS (warunkowy)** | 8 | 9 | 7 | 8 | 7 | Brak blokerów P1: świetna sylweta obu wież z ażurowymi hełmami, dzwonnica z dzwonem i kamienny mur; **P2:** biały prześwit i cienki jak papier okap dzwonnicy, szary zamiast ceglastego gzyms dzwonnicy, ukośny artefakt przy prawym narożniku fasady + brak bocznych przybudówek/przypór, spłaszczony szczyt międzywieżowy, placeholderowa stolarka |
| **Supraśl: monaster i most DW676** (`dw676-suprasl-08`) | Nowy | Unity High PC (izolacja z DW676/rzeką) | **FAIL** | 7 | 7 | 4 | 8 | 4 | **P1:** na moście poprzeczne czarne pasy z-fightingu na jezdni (`suprasl_most_cab.png`), na bramie ukośny biały artefakt siatki przy portalu i przysłonięty w połowie przejazd + fasetkowa szara kopuła bez wolut/krzyża, na cerkwi fasetkowe baszty z plastikowo-jednolitą cegłą bez portalu/hełmów cebulastych i krzyży, płaskie wypalone ściany klasztoru bez okapów i detali |
| **Raduły: kościół** (`s8-09`) | Poprawiony | Unity High PC (izolacja + wycinek S8) | **PASS (warunkowy)** | 8 | 8 | 7 | 8 | 7 | **Wszystkie 4 P1 z R1 zamknięte:** pełny zielony wieniec latarni + szprosy, lancety podniesione na `7,30 m`, pogrubione żebra dzwonnicy + łączniki cofnięte o `0,49 m`, ciepły kremowo-ochrowy tynk + komin i okna wschodnie; drobne P2/P3 (kopiec pod podstawą w wycinku S8, niska korona latarni) i odbiór w pełnym kaflu `s8-09` |
| **Most DW678 na Narwi** (`dw678-09`) | Poprawiony | Unity High PC (wycinek NMT + woda) | **PASS (warunkowy)** | 9 | 9 | 7 | 9 | 7 | **Oba P1 i P2 z R1 zamknięte:** render Unity URP `clear`/`overcast`, wyraźny kontrast W-beam vs ciemniejsza balustrada z rdzawobrązowym pochwytem, widoczna dylatacja `0,40 m`, linie krawędziowe, brak ziarna pod pomostem, stopy filarów i spokojne stożki; drobne P2 styku prawej ścieżki (zielony trójkąt trawy) i przerwy lewej W-beam przy wlocie |
| **Przeprawa DK65 + kolej na Biebrzy** (`dk65-grajewo-09`) | Poprawiony | Unity High PC (wycinek NMT+DK65) | **PASS** | 9 | 9 | 7 | 9 | 8 | **Wszystkie P2 z R1 zamknięte:** usunięte dwa oderwane słupki na zachodnim wlocie, wygładzony beton stożków i filarów, podniesione grodzice (`0,68 m` nad wodą), przygaszony gzyms/balustrady, dodane linie krawędziowe jezdni |
| **Grajewo: kościół, dzwonnica, plac** (`dk65-grajewo-23`) | Poprawiony | Unity High PC (z DK65) | **PASS** | 9 | 9 | 8 | 9 | 8 | **Wszystkie P2 z R1 zamknięte:** gładkie kule latarni na łukowych ramionach, otwarte na wylot arkady dzwonnicy z prześwitem nieba, kamień polny w podmurówce ogrodzenia + otwarte skrzydła bramy, cieplejszy tynk z zaciekami |

---

## 2. Weryfikacja zamknięcia P1/P2 z Rundy 1

| Obiekt | Otwarte w Rundzie 1 | Stan w Rundzie 2 (zweryfikowane na PNG) | Status |
|---|---|---|---|
| **Raduły (`s8-09`)** | **P1:** rozbity wieniec latarni (sterczący szpikulec); lancety na gzymsie `2,63 m`; cienkie żebra dzwonnicy (`0,27 m`) + wystające łączniki + ucięty krzyż `63 m`; zimnoszary tynk i kafelkująca blacha | W `s8-ne-63m-wide.png`, `s8-n-68m.png`, `annex-e.png`: zamknięty 6-ramienny wieniec z patyną i szprosami, lancety podniesione na `7,30 m` ze schodkowymi głowami i opaskami, żebra pogrubione (`1,35→0,46 m`) i łączniki cofnięte `0,49 m`, ciepły kremowy tynk (`166/166/140`), ceglany komin `17,0 m`, okna wschodnie, potwierdzona skala na wycinku S8 (`s8-gis-e/w.png`) | **P1 zamknięte (4/4)** |
| **Narew DW678 (`dw678-09`)** | **P1:** brak renderu Unity URP (`definition_only`); zlewające się srebrne bariery/balustrady bez rdzawobrązowego pochwytu; niewidoczne dylatacje · **P2:** ziarno pod dźwigarami, białe stożki | W `after/narew/{clear,overcast}/cab.png`, `girder_detail.png`, `abutment_west.png`, `river_bank.png`: kompletny odbiór Unity URP High, rdzawobrązowy pochwyt na ciemnoszarej balustradzie wyraźnie oddzielony od ocynku W-beam, widoczna dylatacja `0,40 m` + linie krawędziowe, czyste cieniowanie pod dźwigarami, stopy filarów, spokojne stożki przyczółków | **P1 (2/2) i P2 zamknięte** |
| **Biebrza DK65 (`dk65-grajewo-09`)** | **P2:** 2 oderwane słupki przed zachodnim wlotem; plamisty szum betonu; niska opaska grodzic; sterylne barwy i brak linii krawędziowych | W `after/biebrza/{clear,overcast}/{biebrza_dk65_west,biebrza_dk65_east,biebrza_bank_dk65}.png`: zniknęły oba słupki na zachodnim najeździe, beton stożków i filarów spokojny bez chmurkowego szumu, grodzice podniesione z `0,24 m` do `0,68 m` nad taflą, przygaszony błękit/zieleń, obecne linie krawędziowe | **P2 zamknięte (4/4)** |
| **Grajewo (`dk65-grajewo-23`)** | **P2:** kanciaste fasetkowe kule latarni; płaskie czarne otwory dzwonnicy; gładki beton cokołu ogrodzenia + brak bramy; sterylny pastelowy tynk | W `after/grajewo/{clear,overcast}/{grajewo_front,grajewo_square}.png`: gładkie sfery kloszy i łukowe ramiona lamp, przelotowe arkady dzwonnicy z prześwitem nieba, kamień polny w podmurówce + skrzydła bramy, cieplejsza ochra z zaciekami pod gzymsami | **P2 zamknięte (4/4)** |

---

## 3. Ocena szczegółowa — nowe obiekty i pozostałe uwagi

### A. Zespół kościelny w Korycinie (`codex-hero-korycin-s25`, `dk8-korycin-17`) — **PASS (warunkowy)**

- **Plansza porównawcza:** `sbs/sbs_korycin.jpg` · **Obejrzane źródła:** `unity/after/{clear,overcast}/korycin_{front,belfry,dk8_n,dk8_s}.png`, `blender/after-clear-korycin_*.png`, `unity/porownanie-{clear,overcast}.jpg`, `unity/referencje-obok.jpg`.
- **Co działa:** bardzo duży skok względem bazowych brył regułowych; neogotycka bryła z żółto-ochrowej cegły, dwiema wysokimi wieżami (`53 m` `WORKING_VALUE`) i ażurowymi hełmami kratowymi, smukła sygnaturka na kalenicy, rozeta fasadowa i rząd czterech okulusów nad ostrołukowymi oknami nawy z białymi blendami są natychmiast rozpoznawalne z DK8 (`korycin_dk8_n.png`, `korycin_dk8_s.png`). Kamienna dzwonnica ma prawidłowy otwarty łuk dzwonny z widocznym w środku dzwonem i kamienny mur od DK8.
- **Krytyka vs referencje (`korycin_kosciol_02..05.jpg`, `ortho_korycin_kosciol_zoom.jpg`) i `docs/06`:**
  1. **[P2] Dzwonnica — cienki jak papier okap dachu z białym prześwitem i zły kolor gzymsu (`korycin_belfry.png` vs `05_dzwonnica.jpg`):** namiotowy dach dzwonnicy ma niemal zerową grubość okapu i wisi jak płaski stożek z widocznym **jasnym prześwitem/szczeliną** wzdłuż górnej krawędzi ściany frontowej; połać jest za jasna zamiast ciemnej dachówki zakładkowej z `05_dzwonnica.jpg`. Gzyms międzykondygnacyjny w oryginale stanowi wyraźny spadzisty daszek z **czerwonej dachówki**, a w modelu jest płaskim ciemnoszarym progiem.
  2. **[P2] Ukośny artefakt przy prawym narożniku fasady i brak bocznych naw/przypór (`korycin_dk8_s.png`, `korycin_front.png` vs `02_bok_s_shiftn.jpg`, `03_fasada_dzien.jpg`):** w `korycin_dk8_s.png` na południowo-zachodnim narożniku pod gzymsem wieży sterczy krótka ukośna jasna kreska (wyglądająca jak krawędź brakującej przybudówki/rynny). W rzeczywistości na flankach fasady oraz wzdłuż nawy głównej występują wyraźne niższe przybudówki/kruchty oraz wysunięte przypory ze skośnymi daszkami blaszanymi (`02`, `03`); w modelu zastąpiono je płaską ścianą z poziomym paskiem pod oknami nawy.
  3. **[P2] Spłaszczony szczyt między wieżami, brak fryzu ceglanego i zastępcza stolarka (`korycin_front.png`, `korycin_belfry.png` vs `03`, `05`):** środkowy schodkowy szczyt między wieżami ma w oryginale 5 wysokich, smukłych białych blend i okien, a poniżej wyraźny ciemniejszy dekoracyjny **fryz ceglany** pod gzymsem głównym; w modelu szczyt jest niski i spłaszczony z 4 małymi okienkami. Stolarka drzwi dzwonnicy oraz mała półkolista blenda nad gzymsem są szaro-brązowe z poziomym deskowaniem (placeholder z powodu niedostępności lokalnego `wood_siding`), zamiast ciepłego drewna wrót i ceglastej niszy z `05_dzwonnica.jpg`.
  4. **[P3] Jasna jednorodna blacha dachu i gęstość kraty hełmów (`korycin_dk8_s.png`):** główna połać dachu w `clear`/`overcast` świeci zbyt jasną, sterylną szarobielą bez podziału rąbka, kratownica iglic wieżowych mogłaby być nieco gęstsza z białymi szczycikami bębna z `02_bok_s_shiftn.jpg`, a pełny układ ścieżek brukowych i zieleni wokół muru pozostaje do potwierdzenia w pełnym kaflu `dk8-korycin-17`.

---

### B. Monaster Zwiastowania i most łukowy DW676 w Supraślu (`codex-hero-suprasl-s25`, `dw676-suprasl-08`) — **FAIL**

- **Plansza porównawcza:** `sbs/sbs_suprasl.jpg` · **Obejrzane źródła:** `unity/after/{clear,overcast}/suprasl_{monaster_dw676,brama,cerkiew,most_cab,most_rzeka}.png`, `porownanie-{clear,overcast}.png`, `referencje-obok.png`.
- **Co działa:** dobrze uchwycona kompozycja 7 brył monasteru z BDOT10k (zwłaszcza sylweta 5 wieżyczek cerkwi widoczna znad dachów zabudowań w `suprasl_monaster_dw676.png` z podniesioną centralną latarnią) oraz bardzo dobra ogólna sylweta mostu łukowego DW676 (`suprasl_most_rzeka.png`, `suprasl_most_cab.png`) z 8 parami wieszaków, stężeniami X, słupkami U-1a i wschodnią kładką.
- **Krytyka vs referencje (`monaster_01..05.jpg`, `ortho_suprasl_most_zoom.jpg`) i `docs/06`:**
  1. **[P1] Z-fighting na jezdni mostu DW676 (`suprasl_most_cab.png` w `clear` i `overcast`):** w widoku z kabiny dokładnie na środku przęsła przez asfalt przebijają **nieregularne poprzeczne czarne pasy/plamy** (z-fighting płyty pomostu z warstwą terenu lub starą nawierzchnią drogi pod spodem). W ruchu z kamery ciężarówki będzie to powodować silne migotanie.
  2. **[P1] Uszkodzona geometria narożnika bramy-dzwonnicy i zablokowany przejazd + fasetkowa kopuła (`suprasl_brama.png`, `suprasl_monaster_dw676.png` vs `monaster_03`):** u dołu po prawej stronie od łuku bramy sterczy **biały skośny artefakt siatki z ciemnym trójkątnym wcięciem przy ziemi**; sam otwór bramny jest w połowie wysokości zasłonięty płaską białą przegrodą zamiast głębokiej sieni z brązowymi wrotami. Ponadto górny hełm i iglica bramy mają grubo fasetkowe (`flat-shaded`) 8–10-kątne ściany (efekt taniej gry mobilnej z `docs/06 §2`), brak barokowych spływów wolutowych z wazonami (zamiast nich prosty dwuspadowy skok), brak okrągłego kartusza `IC XC NIKA`, okienek lukarnowych, krzyża, balkonu z balustradą i dzwonów (tylko czarne plamy).
  3. **[P1] Cerkiew Zwiastowania — fasetkowe baszty, plastikowa cegła bez faktury, brak hełmów cebulastych i krzyży (`suprasl_cerkiew.png` vs `monaster_04`):** ściany obronnej cerkwi pokrywa jednolity, gładki brązowo-ceglasty kolor bez widocznego wątku cegły ani rombowej zendrówki; cztery narożne baszty to grube, fasetkowe walce z pionowymi pasami płaskiego cieniowania (`flat shading`), zwieńczone jedynie niskimi szarymi czapeczkami **bez cebulastych hełmów i złotych krzyży**; brak łukowego białego profilu szczytów z blendami (tylko goły biały trójkąt) i głównego portalu wejściowego (płaska czarna plama aż do trawy bez schodów i ościeża).
  4. **[P1] Sterylne, przepalone białe skrzydła klasztoru bez okapów, gzymsów i z urwaną ścianą (`suprasl_monaster_dw676.png`, `suprasl_brama.png` vs `monaster_01`, `monaster_02`):** elewacje wszystkich skrzydeł klasztoru mają zbyt wysokie, wypalone białe albedo bez cokołu, gzymsów międzykondygnacyjnych, opasek okiennych i zacieków; dachy nie mają okapów ani lukarn, okna wyglądają jak płaskie naklejki, a po prawej stronie `suprasl_monaster_dw676.png` biała elewacja urywa się u góry ukośną linią bez widocznego dachu i z pustką za rogiem.
  5. **[P2] Zakończenie kładki i przyczółków mostu DW676 (`suprasl_most_cab.png`, `suprasl_most_rzeka.png`):** z prawej strony kadrów mostu balustrada kładki pieszej ostro urywa się nad trawą na końcu wysepki pomostu, lewy przyczółek w `suprasl_most_rzeka.png` jest pionową jasną ścianą bez stożków skarpowych, na jezdni brak linii krawędziowych, a tafla rzeki ma plamistą powtarzalną teksturę.

---

### C. Pozostałe drobne uwagi (P2/P3) dla zestawów poprawionych

- **Narew DW678 (`codex-hero-fix-bridges-s25`, `cab.png`, `abutment_west.png`):**
  - **[P2]** W `cab.png` po prawej stronie na styku brukowanego chodnika z asfaltową ścieżką mostu wystaje **mały zielony trójkąt trawy wchodzący w krawędź nawierzchni**, a po lewej stronie widać krótką **przerwę między barierą W-beam nasypu a barierą na pomoście** — oba styki do wyrównania/potwierdzenia w pełnym kaflu `dw678-09`.
  - **[P3]** W `abutment_west.png` lewy brzeg betonowego stożka ma lekko pofalowany pas siatki na załamaniu skarpy, a w `cab.png` prawa balustrada ścieżki urywa się ostro na krawędzi przyczółka.
- **Raduły (`codex-hero-fix-raduly-s25`):**
  - **[P2/P3]** W `s8-gis-e.png` i `s8-gis-w.png` pod podstawą kościoła widoczny lekko wypiętrzony ciemny pas terenu NMT (do kontroli po przebudowie pełnego kafla `s8-09` z ekranami S8 i zielenią); korona na szczycie wieńca latarni jest bardzo niska względem wysokiej złotej korony z `ref-2022.jpg` (`P3`), a w najciaśniejszym ujęciu `s8-n-68m.png` szczyt dzwonnicy dotyka górnej krawędzi obrazu.
- **Biebrza (`dk65-grajewo-09`) i Grajewo (`dk65-grajewo-23`):**
  - **[P3]** Dla Biebrzy pozostaje wcześniejsze P3 (podsypka/słupy 3 kV przy przyczółkach kolejowych i blachy węzłowe, drobny prześwit pod lewą kapą na `biebrza_dk65_west.png` do kontroli w kaflu); dla Grajewa 4 sterczyny u nasady iglicy, dopracowanie orła na pomniku oraz weryfikacja osadzenia na kostce brukowej dzwonnicy i dziedzińca w pełnym kaflu `dk65-grajewo-23`.

---

## 4. Lista poprawek P1–P3 (z plikami i propozycjami zmian)

### Priorytet P1 (blokery akceptacji — wymagane dla Supraśla przed integracją/odbiorem)

1. **`suprasl_most` (`dw676-suprasl-08`) — Usunięcie z-fightingu na jezdni mostu łukowego**
   - *Pliki:* `tools/worldgen/streetscape/tied_arch.py`, `tools/worldgen/streetscape/truss_bridge.py`, `tools/worldgen/roads/build_world.py`.
   - *Poprawka:* zlokalizować nakładającą się siatkę drogi/terenu lub zdublowany pas asfaltu na wysokości niwelety przęsła `w61216958` (`suprasl_most_cab.png`), upewnić się że wycięcie drogi bazowej pod hero mostem nie pozostawia współpłaszczyznowych trójkątów pod warstwą jezdni mostu oraz dodać linie krawędziowe.
2. **`suprasl_gate` (`dw676-suprasl-08`) — Naprawa geometrii portalu, otwarcie przejazdu i wygładzenie hełmu bramy**
   - *Plik:* `tools/blender/world/landmarks/make_suprasl.py` (brama-dzwonnica).
   - *Poprawka:* usunąć skośny biały artefakt siatki przy prawym słupie portalu (`suprasl_brama.png`), otworzyć pełny przejazd bramny z głębokim ościeżem i drewnianymi wrotami w głębi, zastąpić prosty dwuspadowy skok bocznymi spływami wolutowymi z wazonami (`monaster_03`), zastosować `smooth shading` / wyższy podział łuków kopuły i bębna oraz dodać kartusz `IC XC NIKA`, okienka lukarnowe, krzyż, balustradę dzwonnicy i dzwony.
3. **`suprasl_church` (`dw676-suprasl-08`) — Wątek ceglany, wygładzone baszty, hełmy cebulaste z krzyżami i portal**
   - *Plik:* `tools/blender/world/landmarks/make_suprasl.py` (cerkiew Zwiastowania) + katalog materiałów `art-source/world/materials/`.
   - *Poprawka:* nałożyć teksturę czerwonej cegły w odpowiedniej skali zamiast gładkiego brązowego koloru, włączyć gładkie cieniowanie (`smooth shading` / `auto-smooth`) na czterech okrągłych basztach, zamodelować cebulaste zwieńczenia baszt z krzyżami (`monaster_04`), zaokrąglić białe szczyty z blendami oraz wykonać wgłębiony portal wejściowy ze schodami zamiast czarnej płaskiej plamy.
4. **`suprasl_{west,north,palace,sw,theologian}` (`dw676-suprasl-08`) — Redukcja wypalonej bieli ścian, dodanie okapów, gzymsów i dachu**
   - *Plik:* `tools/blender/world/landmarks/make_suprasl.py`, `art-source/world/materials/`.
   - *Poprawka:* obniżyć albedo białego tynku (zgodnie z `docs/06` — brak sterylnej bieli, dodać cokół, gzymsy i delikatny brud pod okapami), wysunąć okapy dachów poza lico ścian z rynną/podbitką, urozmaicić dachy lukarnami i kominami (`monaster_01`, `02`) oraz zamknąć urwaną prawą elewację z `suprasl_monaster_dw676.png`.

### Priorytet P2 (jakość i realizm `docs/06` — Korycin + drobne styki po poprawkach)

1. **`korycin` (`dk8-korycin-17`) — Okap i gzyms dzwonnicy, usunięcie artefaktu narożnika, przybudówki i szczyt fasady**
   - *Plik:* `tools/blender/world/landmarks/make_korycin.py`.
   - *Poprawka:* zamknąć biały prześwit pod dachem dzwonnicy i nadać okapowi realną grubość + ciemną dachówkę (`05_dzwonnica.jpg`), zmienić szary pas międzykondygnacyjny na spadzistą czerwoną dachówkę, wyciąć ukośny jasny artefakt przy prawym narożniku fasady (`korycin_dk8_s.png`), dodać brakujące boczne przybudówki przy fasadzie oraz przypory korpusu z daszkami (`02`, `03`), podwyższyć pionowe blendy szczytu między wieżami z pasem fryzu ceglanego oraz zastąpić szaro-brązowy placeholder stolarki ciepłą teksturą drewnianą (po zapewnieniu `wood_siding`) i ceglastym tłem górnej niszy dzwonnicy.
2. **`narew_dw678` (`dw678-09`) — Wyrównanie styku prawej ścieżki i lewej bariery W-beam na wlocie**
   - *Plik:* `tools/worldgen/streetscape/beam_bridge.py` + sprawdzenie przy przebudowie kafla `dw678-09`.
   - *Poprawka:* usunąć zielony trójkąt trawy wystający pod prawą ścieżkę w `cab.png` i zamknąć krótką przerwę między najazdową barierą W-beam po lewej stronie a początkiem balustrady mostu.
3. **`suprasl_most` (`dw676-suprasl-08`) — Zakończenie kładki i stożki przyczółka**
   - *Plik:* `tools/worldgen/streetscape/tied_arch.py`.
   - *Poprawka:* łagodnie wyprowadzić lub podpiąć koniec balustrady wschodniej kładki do dojazdu, dodać skośne stożki umocnienia przy przyczółkach (`suprasl_most_rzeka.png`) i wyeliminować plamiste powtarzanie tekstury rzeki.
4. **`radule_church` (`s8-09`) — Kontrola osadzenia w pełnym kaflu S8**
   - *Poprawka:* po `build_world --region s8-09` zweryfikować w `VisualQA` styk podstawy kościoła z NMT (usunięcie ciemnego wybrzuszenia spod ławy z `s8-gis-e/w.png`) oraz widoczność zza ekranów i zieleni S8.

### Priorytet P3 (drobne szlify wykończeniowe)

1. **`korycin`:** przyciemnić i zróżnicować rąbki zbyt jasnej blachy dachu głównego (`korycin_dk8_s.png`), zagęścić ażur kraty iglic i dodać białe szczyciki bębnów wieżowych.
2. **`radule_church`:** podnieść i rozbudować złotą koronę na szczycie wieńca latarni (`ref-2022.jpg`), złagodzić pomarańczowy pas brudu u samej podstawy dzwonnicy i skorygować kadr `s8-n-68m` o kilka stopni w górę.
3. **`narew_dw678` / `biebrza` / `grajewo`:** wygładzić krawędź lewej płyty stożka przyczółka Bokin (`abutment_west.png`), sprawdzić drobny prześwit pod lewą kapą na `biebrza_dk65_west.png` + dodać krótki fragment podsypki/słupów 3 kV przy mostach kolejowych Biebrzy oraz zweryfikować w pełnym kaflu kostkę brukową dziedzińca i 4 sterczyny iglicy Grajewa.
