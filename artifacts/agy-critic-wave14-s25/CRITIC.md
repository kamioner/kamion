# Krytyk wizualny fali 14 (anti-AI-slop, `docs/06_GRAFIKA_ANTI_AI_SLOP.md`)

- **Zadanie:** `agy-critic-wave14-s25` (tylko raport, bez zmian kodu i bez uruchamiania Unity).
- **Źródło klatek:** `C:\Users\matma\Documents\Claude\kamion\artifacts\regen-wave-14-s24\vqa\{before,after}\<kafel>\High-{clear,overcast}\*.png` (render High 1920×1080, MSAA 4, `renderScale=1`, izolacja `-Neighbours none`).
- **Miniatury i SBS:** `artifacts/agy-critic-wave14-s25/thumbs/` (52 miniatury 960×540 JPEG) oraz `artifacts/agy-critic-wave14-s25/sbs/` (26 par SBS `before | after` 960×294 + 2 plansze zbiorcze P1/P2 `p1_highlight_world.jpg`, `p1_highlight_tykocin_dw671.jpg`).
- **Zakres obejrzanych kadrów:** 25 unikalnych kamer na 5 kaflach (łącznie 35 miniatur i par SBS w wariantach `High-clear` i `High-overcast`), obejmujących: trasę, skrzyżowania/ronda, horyzont/daleki plan, roślinność bliską/szpalery/uprawy, zabudowę przemysłową/wiejską/historyczną, Rynek Tykocina z mostem na Narwi oraz kabinę z HUD i lusterkami.

---

## 1. Werdykt zbiorczy na kafle

| Kafel | Werdykt | Główne postępy przed→po | Blokery P1 / główne uwagi P2 |
| --- | --- | --- | --- |
| `bialystok-industrial-c` | **FAIL** | Zmniejszenie masy koron w `edge-east` (MAE 5,87), spadek `trisExact` o −95 386 w `stretch-04`, spójne chmury i oświetlenie `overcast` | **P1:** brak cieni kontaktowych/AO pod kontenerami/autami w `overcast`; kanciaste bloki żywopłotów `berberis`. **P2:** sterylne elewacje hal i biurowca, jaskrawo-zielona plama skarpy w `stretch-04`, sterylna szyba kabiny |
| `dk65-07` | **FAIL** | Duża poprawa szpalerów (`drive-wood` MAE 18,51; `route-s0144` MAE 13,78): zróżnicowane gatunki (dęby), luki, naturalne korony | **P1:** krzew/sosna wisząca w powietrzu na trawniku w `drive-kozince` (zastane z `before`). **P2:** rząd „żołnierzyków” `verge_flora` na poboczu, urwany murek przy zjeździe (`drive-wood`), płaska miedza pól (`hv0351-far-e`) |
| `dw671-tykocin-03` | **PASS (warunkowy)** | Przerzedzenie i zróżnicowanie koron w szpalerze (`route-s0157` MAE 9,38); spójne polskie płoty i zabudowa w `route-s0783`, `route-s1722` | **Brak P1.** **P2:** ząbkowany szew chodnik–podjazd (`route-s1722`), szeregowość `verge_flora` (`cab-view-0-fov55-hud`), balonowe drzewka w ogrodach (`route-s0783`), żywopłot przenikający siatkę |
| `knyszyn-w` | **FAIL** | Odblokowanie kamery `dk65-polna` (MAE 54,43), znacznie lepsze szpalery z młodymi brzozami i lukami (`route-s1562` MAE 20,58; `dk65-north-edge-in` MAE 24,34) | **P1:** kukurydza wyglądająca jak sztywne kartonowe mury/szachownice + 5 samotnych kępek na żółtym polu (`dk65-polna`, `dk65-goniadzka`). **P2:** regularne rzędy kępek na fasetkowej skarpie rowu z czarnymi cieniami, rząd `verge_flora`, puste otoczenie stodoły |
| `tykocin` | **FAIL** | Nowe płyty chodnikowe w `limit-b16-bridge-n-100m` (MAE 4,98), skrzynki z kwiatami i układ placu na Rynku (`look-tykocin-plaza-se` MAE 3,82), świetny pomnik Czarnieckiego i most kratownicowy | **P1:** płyty chodnika mostu wiszące w powietrzu po obu stronach przyczółka (`look-narew-portal-s`); 5-piętrowy płaski blok obok Rynku + Z-fighting na chodniku (`water-oblique-bridge`). **P2:** silna mora/kafelkowanie kostki (`look-tykocin-plaza-se`), współczesne wysokie latarnie za pomnikiem, rząd 5 identycznych tuj i betonowe korytka (`look-tykocin-rynek-s`) |

---

## 2. Liczby `stats.txt` (przed → po, `High-clear` / `High-overcast`)

- **`bialystok-industrial-c`** (69 wspólnych kamer): `trisExact` Δ `−95 386 .. +1 436` (mediana `−39 410`), max `cab-mirror-front` `2 620 542 → 2 609 768` (wciąż > 2,0 M z lustrem), `stretch-04` `1 801 787 → 1 706 401`, `drawsEst` Δ `−2 .. +7`.
- **`dk65-07`** (58 wspólnych kamer): `trisExact` Δ `−11 844 .. +948` (mediana `−8 000`), max `plate-trailer` `1 322 307 → 1 314 297`, `drawsEst` Δ `+0 .. +6`.
- **`dw671-tykocin-03`** (53 wspólne kamery): `trisExact` Δ `−2 444 .. +14 414` (mediana `+4 375`), max `lamp-truck` `1 837 251 → 1 842 429`, `route-s0783` `1 214 644 → 1 229 058`, `drawsEst` Δ `+0 .. +10`.
- **`knyszyn-w`** (66 wspólnych kamer): `trisExact` Δ `−15 590 .. +8 019` (mediana `−6 723`), max `plate-trailer` `1 707 866 → 1 707 875`, `drawsEst` Δ `+0 .. +7`.
- **`tykocin`** (79 wspólnych kamer + 4 nowe): `trisExact` Δ `−1 018 .. +45 986` (mediana `+6 199`), max `route-s1121` `1 577 373 → 1 623 025`, `look-tykocin-rynek-s` `1 283 154 → 1 327 377`, `drawsEst` Δ `+0 .. +10`.

---

## 3. Ocena kadru po kadrze

### A. `bialystok-industrial-c`

1. **`stretch-02` (`High-clear`)** — *zabudowa przemysłowa i parking* (`thumbs/bialystok-industrial-c/High-clear__stretch-02.jpg`)
   - **Co wygląda realnie:** zużycie i spękania asfaltu, wzór kostki brukowej na parkingu po prawej z cieniem latarni na podstawie fundamentowej, skala samochodów i linii WN w tle za estakadą.
   - **Co jak gra mobilna / AI slop:** niebieski budynek po lewej to bardzo płaska, „plastikowa” bryła z identycznymi ciemnymi prostokątami okien bez ościeży, parapetów i zacieków; biały wieżowiec po prawej ma gładką boczną ścianę z równą siatką małych okien bez brudu przy cokole; biała furgonetka po lewej ma sterylny lakier i lekko uniesione/płaskie tylne koło; cienki zielony pasek przy lewej krawędzi asfaltu.
   - **Przed → po:** brak istotnych zmian wizualnych (MAE < 0,65).

2. **`stretch-04` (`High-clear` i `High-overcast`)** — *estakada, zjazd, oznakowanie, żywopłot* (`thumbs/bialystok-industrial-c/High-clear__stretch-04.jpg`, `High-overcast__stretch-04.jpg`)
   - **Co wygląda realnie:** estakada z biało-czerwonym pasem, polskie znaki (`C-5`, `D-6`, drogowskaz `Warszawa / Ełk`), wiarygodna nawierzchnia asfaltowa, łuk chodnika z kostki po prawej, świetne chmury (`clear`) i miękkie pochmurne niebo (`overcast`).
   - **Co jak gra mobilna / AI slop:** **brązowy żywopłot (`hedge_berberis`) na pierwszym planie po prawej** wygląda jak kanciasty, lity prostopadłościan/wałek oklejony korą (szczególnie w `overcast` traci fakturę i wygląda jak brązowy murek); **pod płotem na skarpie po prawej w oddali** świeci mała plama nienaturalnie nasyconej, jaskrawo-zielonej trawy; trawa na pierwszym planie ma widoczne powtarzalne kafelkowanie białych/żółtych kropek bez brudu przy krawężniku.
   - **Przed → po:** kadr zachował układ, `trisExact` spadło o `−95 386` bez utraty jakości brył głównych.

3. **`edge-east` (`High-clear`, SBS `before | after`)** — *szpaler przy krawędzi kafla* (`sbs/sbs__bialystok-industrial-c__edge-east.jpg`)
   - **Co wygląda realnie:** jezdnia z koleinami i łatami, poprawna zapora końca kafla (artefakt izolacji `-Neighbours none`).
   - **Co jak gra mobilna / AI slop:** biały 3-piętrowy budynek po lewej wygląda jak sterylny biały sześcian z równą siatką okien bez zacieków i głębi; zielony pas trawy po prawej wykazuje powtarzalny deseń.
   - **Przed → po (MAE 5,87):** w `after` korony drzew po prawej zostały wyraźnie przerzedzone i zróżnicowane wysokościowo względem zbitej masy w `before`, choć pojedyncze kępy liści mają nieco ciemny, plamisty kontur.

4. **`g3a-rondo-bie-approach` (`High-clear`)** — *skrzyżowanie / rondo pod estakadą* (`thumbs/bialystok-industrial-c/High-clear__g3a-rondo-bie-approach.jpg`)
   - **Co wygląda realnie:** kominy elektrociepłowni, zbiornik z niebieskim pasem, linie WN i estakada bardzo dobrze budują tożsamość Białegostoku; układ znaków `C-12`/`A-7`/`D-6` wiarygodny.
   - **Co jak gra mobilna / AI slop:** po obu stronach powtarza się ten sam problem kanciastych, przypominających murki żywopłotów `hedge_berberis`; środkowa wysepka z kostki wygląda lekko jak płaska wklejona płyta o zbyt ostrej krawędzi na tle asfaltu; sterylny trawnik bez wydeptanych stref przy przejściu.
   - **Przed → po:** bez regresji (MAE 0,13).

5. **`route-onramp-andersa` (`High-clear`)** — *wjazd, pasy, latarnie, horyzont* (`thumbs/bialystok-industrial-c/High-clear__route-onramp-andersa.jpg`)
   - **Co wygląda realnie:** geometria pasów, strzałka kierunkowa, linie WN, odległy blok wielkopłytowy na horyzoncie i plac z naczepami pod halą po prawej.
   - **Co jak gra mobilna / AI slop:** metalowy słup latarni na pierwszym planie po prawej wyrasta wprost z zielonej trawy bez stopy fundamentowej i cienia kontaktowego (wygląda jak wklejony); ostry klin wysepki po lewej ma płaską, gładką zieleń z rozmytym stykiem krawężnika; przy linii horyzontu po prawej pas chmur/mgły jest nieco zbyt ciemny.
   - **Przed → po:** bez regresji (MAE 0,24).

6. **`cab-view-0-fov55-hud` (`High-clear` i `High-overcast`)** — *kabina kierowcy z HUD i lusterkami* (`thumbs/bialystok-industrial-c/High-clear__cab-view-0-fov55-hud.jpg`, `High-overcast__cab-view-0-fov55-hud.jpg`)
   - **Co wygląda realnie:** bardzo mocna kabina — tekstura i szwy kierownicy, czytelne zegary, uchwyt na telefon, notes na desce, w pełni użyteczne i ostre lusterka boczne z widokiem naczepy i placu.
   - **Co jak gra mobilna / AI slop:** **w `High-overcast` brak cieni kontaktowych/AO powoduje wrażenie lewitowania** — szary i zielony kontener po prawej, biały sedan i palety po lewej wyglądają jak wklejone na kostkę bez zaciemnienia pod spodem; biały kwit na desce po prawej to czysta biała plama bez druku; **przednia szyba jest całkowicie sterylna** (brak choćby subtelnego odbicia deski, kurzu czy maski wycieraczek z `docs/06` sekcja 4); przycisk HUD `Klakson` lekko nachodzi na dolną lewą krawędź ekranu zegarów przy FOV 55.
   - **Przed → po:** brak regresji.

---

### B. `dk65-07`

7. **`drive-wood` (`High-clear`, `after` + SBS)** — *szpaler przy trasie i zjazd* (`thumbs/dk65-07/High-clear__drive-wood.jpg`, `sbs/sbs__dk65-07__drive-wood.jpg`)
   - **Co wygląda realnie:** nawierzchnia asfaltowa z łatami i spękaniami siatkowymi na pierwszym planie, zróżnicowana linia koron po prawej po fali 14 (dęby, klony, prześwity).
   - **Co jak gra mobilna / AI slop:** po prawej wzdłuż linii krawędziowej drogi brązowe kępki szczawiu (`verge_flora`) rosną w regularnym sznureczku co ~1–1,5 m jak „żołnierzyki”; przy zjeździe po lewej betonowy murek krawężnika/przepustu urywa się nagle pod kątem prostym nad trawą.
   - **Przed → po (MAE 18,51):** duża poprawa naturalności szpaleru po prawej (koniec ściany klonów); po lewej zniknęły 2 drzewa za zjazdem (efekt losowania luk `missing_share`), odsłaniając goły słup latarni.

8. **`route-s0144` (`High-clear`, SBS)** — *prosty odcinek DK65 ze szpalerem* (`sbs/sbs__dk65-07__route-s0144.jpg`)
   - **Co wygląda realnie:** koleiny, spękania, słupki prowadzące U-1a i znak B-33 (`90`), bardzo wiarygodne cienie koron na asfalcie.
   - **Co jak gra mobilna / AI slop:** ponownie widoczny równy rządek drobnych bylin przy prawym poboczu oraz bardzo płaskie zielone łąki w tle za drzewami.
   - **Przed → po (MAE 13,78):** wyraźne rozbicie monotonnej ściany drzew z `before` na zróżnicowane gatunki i przerwy w koronach.

9. **`drive-kozince` (`High-clear` i `High-overcast` + SBS)** — *skrzyżowanie w zabudowie wiejskiej i las* (`thumbs/dk65-07/High-clear__drive-kozince.jpg`, `High-overcast__drive-kozince.jpg`, `sbs/sbs__dk65-07__drive-kozince.jpg`)
   - **Co wygląda realnie:** układ drogi z wjazdem do Kozińc, asfalt z łatami i włazem, dachy zabudowań po prawej.
   - **Co jak gra mobilna / AI slop:** **[P1 BLOKER]** na trawniku po prawej (nad rowem, przed drogą boczną) **mała sosna/krzew ewidentnie wisi w powietrzu** — cień leży kilkanaście pikseli poniżej podstawy pnia zarówno w `High-clear`, jak i w `High-overcast` (widać pustą przestrzeń pod pniem); dodatkowo po lewej w rowie gęsto ustawione pnie brzóz mają bardzo jasną, powtarzalną korę na ciemnej, płaskiej podłodze leśnej, a po prawej rząd szczawiu i ostre czarne cienie kępek trawy na skarpie.
   - **Przed → po:** jak pokazuje SBS `before | after`, wiszący krzew występował już w `before` (nie jest to regresja fali 14, ale wada nie została wyłapana).

10. **`hv0351-far-e` (`High-clear`)** — *daleki plan i horyzont* (`thumbs/dk65-07/High-clear__hv0351-far-e.jpg`)
    - **Co wygląda realnie:** linia lasu na horyzoncie w dalekim planie ma dobrą, spokojną paletę Podlasia i zróżnicowany zarys koron.
    - **Co jak gra mobilna / AI slop:** granica między zieloną łąką na pierwszym planie a żółtym polem w środku kadru jest zupełnie gładką, rozmytą krzywą bez miedzy, krzaków i tekstury bruzd; na dole kadru widać cień słupa bez widocznego obiektu w kadrze (kwestia ustawienia kamery).
    - **Przed → po:** w `stats.txt` spadek o `−11 834` tris bez pogorszenia horyzontu.

11. **`cab-mirror-front` (`High-clear`, SBS)** — *wnętrze górnej strefy kabiny i lusterko rampowe* (`sbs/sbs__dk65-07__cab-mirror-front.jpg`)
    - **Co wygląda realnie:** rama okna, słupek A, boczne lusterko z wyraźnym odbiciem drogi.
    - **Co jak gra mobilna / AI slop:** szeroka półka/osłona przeciwsłoneczna u góry ma bardzo płaskie, niemal jednobarwne ciemnoszare cieniowanie bez detalu plastiku/tkaniny; zmiana tła (MAE 18,85) wynika wyłącznie z nowego drzewa za szybą po fali 14.

---

### C. `dw671-tykocin-03`

12. **`route-s0157` (`High-clear`, SBS)** — *wjazd ze szpalerem i barierą* (`sbs/sbs__dw671-tykocin-03__route-s0157.jpg`)
    - **Co wygląda realnie:** stalowa bariera energochłonna, pasy, proporcje domków w oddali, chmury i oświetlenie.
    - **Co jak gra mobilna / AI slop:** z prawej w `after` korony stały się bardziej naturalne i ażurowe (MAE 9,38), choć na zboczu przy prawej krawędzi pola nadal widać gładki żółty teren.
    - **Przed → po:** wyraźna poprawa sylwetek szpaleru po prawej stronie.

13. **`route-s0783` (`High-clear`)** — *przejazd przez wieś, ogrodzenia, linie napowietrzne* (`thumbs/dw671-tykocin-03/High-clear__route-s0783.jpg`)
    - **Co wygląda realnie:** bardzo przekonujące polskie ogrodzenia (sztachety ze skrzynką na listy po lewej, siatka na podmurówce po prawej), czerwony zjazd z kostki, przewody napowietrzne na latarniach, spękany asfalt.
    - **Co jak gra mobilna / AI slop:** dwa drzewa ozdobne w ogródku po prawej i kulisty krzew wyglądają jak „balony na patyku” z gładkimi, niskopoligonalnymi kartami; przy słupku bramy w prawym dolnym rogu wystaje jaskrawo-zielony trójkącik trawy/przebicia siatki; długi chodnik ma powtarzalny wzór bez brudu i chwastów w szczelinach, a elewacje domów nie mają rynien i zacieków pod oknami.
    - **Przed → po:** `+14 414` tris, brak regresji.

14. **`route-s1722` (`High-clear`)** — *zabudowa wzdłuż DW671* (`thumbs/dw671-tykocin-03/High-clear__route-s1722.jpg`)
    - **Co wygląda realnie:** metalowa brama z ceglaną podmurówką po prawej, drewniany płot po lewej, łaty na asfalcie, brzozy w ogrodach.
    - **Co jak gra mobilna / AI slop:** **szew między chodnikiem z kostki a beżowym podjazdem po prawej** jest poszarpany w wyraźne „ząbki piły” (`pavements.py`); po lewej w głębi ciemnozielony kanciasty żywopłot przecina/wystaje przez płot z siatki; duży biały 3-kondygnacyjny dom po lewej ma sterylne ściany bez rur spustowych i detalu cokołu.

15. **`cab-view-0-fov55-hud` (`High-clear` i `High-overcast`)** — *widok kierowcy z HUD na trasie zamiejskiej* (`thumbs/dw671-tykocin-03/High-clear__cab-view-0-fov55-hud.jpg`, `High-overcast__cab-view-0-fov55-hud.jpg`)
    - **Co wygląda realnie:** w `overcast` bardzo dobrze wygląda mokrawy/ciemny asfalt z łatą i refleksy na górze kierownicy, a lusterka są w pełni czytelne.
    - **Co jak gra mobilna / AI slop:** wzdłuż prawego pobocza brązowe kępki `verge_flora` stoją w bardzo równym rzędzie co ~1–1,5 m; lewy szpaler drzew na tym odcinku wciąż tworzy dość ciemną, jednolitą ścianę; szyba przednia sterylna jak w `bialystok-industrial-c`.
    - **Przed → po (MAE 6,74):** zmiana wynika głównie z odświeżenia szpaleru drzew po prawej i oświetlenia chmur.

---

### D. `knyszyn-w`

16. **`dk65-polna` (`High-clear` i `High-overcast` + SBS)** — *pobocze, rów, pola uprawne, linie WN* (`thumbs/knyszyn-w/High-clear__dk65-polna.jpg`, `High-overcast__dk65-polna.jpg`, `sbs/sbs__knyszyn-w__dk65-polna.jpg`)
    - **Co wygląda realnie:** bardzo dobra wieloprzewodowa linia WN na horyzoncie, młoda brzoza nasadzona w luce szpaleru po lewej i kształt dorosłych drzew w `after`.
    - **Co jak gra mobilna / AI slop:** **[P1 BLOKER]** po prawej (i w głębi po lewej) **łan kukurydzy wygląda jak sztywny, kartonowy płot/mur w kratkę** o równej górnej krawędzi, a na żółtym ściernisku po lewej stoi **5 samotnych zielonych „klocków” kukurydzy** oderwanych od reszty uprawy (`field_crops.py`); ponadto na prawej skarpie rowu widać **fasetkowe (trójkątne) załamania terenu** i **regularnie rozsiane kępki trawy z identycznym czarnym ukośnym cieniem u podstawy** (jeszcze bardziej sztuczne w `overcast`).
    - **Przed → po (MAE 54,43):** w `before` kamera była całkowicie zasłonięta liśćmi drzewa — w `after` kadr jest odblokowany i czytelny.

17. **`dk65-north-edge-in` (`High-clear`, SBS)** — *wjazd północny DK65* (`sbs/sbs__knyszyn-w__dk65-north-edge-in.jpg`)
    - **Co wygląda realnie:** asfalt, chmury, odległe słupy WN i proporcje szpaleru.
    - **Co jak gra mobilna / AI slop:** w rowie po prawej ponownie powtarzalne, kanciaste cienie pod kępkami trawy i gładkie pola za drzewami.
    - **Przed → po (MAE 24,34):** bardzo korzystna zmiana sylwetki szpaleru po prawej — bardziej naturalna korona dębowa/liściasta zamiast ciężkiego bloku liści.

18. **`route-s1562` (`High-clear`, SBS)** — *trasa DK65, brzozy i dęby* (`sbs/sbs__knyszyn-w__route-s1562.jpg`)
    - **Co wygląda realnie:** koleiny na asfalcie, słupek U-1a, cienie na jezdni, urozmaicenie koron po lewej i prawej.
    - **Co jak gra mobilna / AI slop:** po prawej w `after` biały pień brzozy ma zbyt jasny, kontrastowy wzór kory i nieco sztywne zwisające karty gałązek; wzdłuż prawego skraju asfaltu znów idzie równy sznureczek brązowych kępek `verge_flora`.
    - **Przed → po (MAE 20,58):** znacząca poprawa różnorodności gatunkowej i rytmu przerw w szpalerze.

19. **`dk65-goniadzka` (`High-clear`)** — *zabudowa gospodarcza, pole kukurydzy, szpaler* (`thumbs/knyszyn-w/High-clear__dk65-goniadzka.jpg`)
    - **Co wygląda realnie:** świetnie postarzony dach z eternitu na stodole po prawej (realistyczne zacieki i plamy!), bardzo naturalny asfalt z poprzecznymi spękaniami i cieniem drzewa.
    - **Co jak gra mobilna / AI slop:** **[P1]** po lewej długi pas kukurydzy wygląda jak rząd prostokątnych zielonych parawanów/żywopłotów z ciemną kratką; po prawej stodoła stoi na sterylnym, równym trawniku bez podwórka, dojazdu, płotu czy chwastów przy ścianie; w rowach regularny rząd krzaczków `verge_flora`.
    - **Przed → po (MAE 11,62):** wyraźna poprawa rytmu szpalerów w głębi.

20. **`dk65-fields-nw` (`High-clear`)** — *otwarta przestrzeń pól i horyzont* (`thumbs/knyszyn-w/High-clear__dk65-fields-nw.jpg`)
    - **Co wygląda realnie:** realistyczne koleiny kół i spękania na DK65, wyważona przygaszona paleta Podlasia.
    - **Co jak gra mobilna / AI slop:** rozrzucone na dalekich polach drobne samotne krzaczki tworzą powtarzalną siatkę kropek; na lewym polu równoległe, nieco rozmyte bruzdy orne wyglądają proceduralnie; wzdłuż prawego pobocza szpaler żółtych i brązowych roślin `verge_flora` w równym odstępie.
    - **Przed → po:** bez regresji.

---

### E. `tykocin`

21. **`look-tykocin-plaza-se` (`High-clear` i `High-overcast` + SBS)** — *Rynek Tykocina (widok SE)* (`thumbs/tykocin/High-clear__look-tykocin-plaza-se.jpg`, `High-overcast__look-tykocin-plaza-se.jpg`, `sbs/sbs__tykocin__look-tykocin-plaza-se.jpg`)
    - **Co wygląda realnie:** skala zabytkowego placu, pomnik Czarnieckiego w osi, kratowy układ czerwono-szarego bruku, nowe drewniane skrzynie z kwiatami i ławki, naturalne zachmurzenie w `overcast`.
    - **Co jak gra mobilna / AI slop:** **chodnik z jasnoszarej kostki na pierwszym planie ma zbyt wysoki kontrast ciemnej fugi i tworzy silne kafelkowanie / efekt mory (moiré)**; między tym chodnikiem a brukowaną jezdnią po lewej przebija wąski zielony pasek trawy; na trawniku po prawej widoczny ząbkowany styk z brukiem; w głębi po prawej dwa domy stojące obok siebie mają niemal bliźniacze dachy z symetrycznymi lukarnami; nowoczesne aluminiowe latarnie wystają ponad plac.
    - **Przed → po (MAE 3,82):** dodane skrzynie z kwiatami ADR 0320 poprawiają odbiór placu względem pustych ławek w `before`.

22. **`look-tykocin-czarniecki` (`High-clear`)** — *Pomnik Stefana Czarnieckiego z bliska* (`thumbs/tykocin/High-clear__look-tykocin-czarniecki.jpg`)
    - **Co wygląda realnie:** świetna bryła pomnika z patyną cokołu, buława, detale stroju, ogrodzenie i donice kwiatowe na bazie z kamienia; wachlarzowy wzór bruku wokół cokołu.
    - **Co jak gra mobilna / AI slop:** **tuż za cokołem pomnika wyrasta współczesna wysoka aluminiowa latarnia drogowa** psująca historyczny charakter kadru; dwie tabliczki na frontowej ścianie cokołu są zbyt jasne (niemal białe bez czytelnego reliefu/inskrypcji); domy za placem mają sterylne, czyste elewacje bez rur spustowych i brudu cokołowego.

23. **`look-tykocin-rynek-s` (`High-clear`)** — *południowa pierzeja Rynku* (`thumbs/tykocin/High-clear__look-tykocin-rynek-s.jpg`)
    - **Co wygląda realnie:** wachlarzowy bruk Rynku z ceglastą kratą, proporcje parterowej zabudowy po lewej.
    - **Co jak gra mobilna / AI slop:** **5 niemal identycznych ciemnozielonych tuj stożkowych** przed domem w centrum stoi jak rząd plastikowych pionków; obok nich szary płaski budynek bez detalu okien; **na trawniku po lewej stoją dwa sterylne, ostrokrawędziowe szare betonowe „korytka”** bez zacieków i AO w narożach; czarny dach domu w centrum to niemal jednolity czarny trójkąt bez faktury dachówki.
    - **Przed → po:** `+44 223` tris (m.in. geometria Rynku/pomnika r3/r4), brak wizualnych regresji na samym pomniku.

24. **`look-narew-portal-s` (`High-clear` + SBS)** — *wjazd na most kratownicowy nad Narwią* (`thumbs/tykocin/High-clear__look-narew-portal-s.jpg`, `sbs/sbs__tykocin__look-narew-portal-s.jpg`)
    - **Co wygląda realnie:** stalowa konstrukcja kratownicy łukowej mostu, znaki U-1e w żółto-czarne pasy, biało-niebieskie barierki, pasy trzcin nad rzeką.
    - **Co jak gra mobilna / AI slop:** **[P1 BLOKER]** **po obu stronach przed przyczółkiem betonowe płyty chodników mostu wystają i wiszą w powietrzu nad trawą/skarpą**, a słupki stalowych barier energochłonnych stoją nad pustką bez podparcia przyczółka; pas kostki brukowej na dole kadru kończy się nagle równą linią jak ucięty dywanik przed asfaltem mostu.
    - **Przed → po:** usterka wiszących chodników obecna już w `before` (nie naprawiona w fali 14).

25. **`limit-b16-bridge-n-100m` (`High-clear`, SBS)** — *dojazd do mostu od północy* (`sbs/sbs__tykocin__limit-b16-bridge-n-100m.jpg`)
    - **Co wygląda realnie:** łagodny łuk drogi na wale/nasypie, sylwetka mostu na horyzoncie, zróżnicowane korony drzew po lewej w `after`.
    - **Co jak gra mobilna / AI slop:** bruk na samej jezdni nadal ma nieco zbyt mocny kontrast fugi i efekt kafelkowania; niska biała/szara zabudowa po lewej wygląda bardzo schematycznie (płaskie bryły z ciemnymi kwadratami zamiast okien).
    - **Przed → po (MAE 4,98):** wyraźna poprawa chodnika po prawej (`pavement_rules` ADR 0349 — większe betonowe płyty zamiast drobnej migoczącej kostki z `before`).

26. **`water-oblique-bridge` (`High-clear`)** — *panorama Tykocina, Narwi i mostu* (`thumbs/tykocin/High-clear__water-oblique-bridge.jpg`)
    - **Co wygląda realnie:** zakola Narwi, szachownica pól i łąk na północnym brzegu, most kratownicowy i trzcinowiska wzdłuż rzeki bardzo wiernie oddają krajobraz Podlasia.
    - **Co jak gra mobilna / AI slop:** **[P1 BLOKER]** tuż przy zabytkowym Rynku po lewej stoi **gigantyczny 5-piętrowy sterylny blok biurowo-mieszkalny z płaskim dachem** i powtarzalną siatką okien z klimatyzatorami (zamiast historycznej bryły / poprawnej liczby kondygnacji), obok niego płaski biały kwadratowy budynek z dziedzińcem bez dachu spadzistego, a za mostem po prawej kolejny biały blok wielorodzinny na łąkach; **na chodniku wzdłuż lewej ściany 5-piętrowego bloku widać wyraźny Z-fighting (poszarpane białe plamy)**; tafla Narwi jest zbyt jednorodnie płaska bez drobnego falowania.

---

## 4. Lista poprawek P1 i P2 (z przypisanym generatorem / plikiem)

### Priorytet P1 (blokery jakości `docs/06` — wymagane przed dopuszczeniem kafli)

1. **`dk65-07` / `drive-kozince` — Drzewo/krzew unoszący się w powietrzu na prawym trawniku**
   - *Dowód:* `thumbs/dk65-07/High-clear__drive-kozince.jpg`, `High-overcast__drive-kozince.jpg`, `sbs/p1_highlight_world.jpg`.
   - *Generator/plik:* `tools/worldgen/streetscape/vegetation.py` / `tools/worldgen/streetscape/small_trees.py` / `tools/worldgen/streetscape/plots.py` (ew. `tools/worldgen/terrain_mesh/conform.py`).
   - *Sugestia:* Wymusić próbkowanie wysokości z finalnej siatki terenu (`zsurf` / `z_at` po uformowaniu rowów i skarp) dla wszystkich drzew/krzewów z działek/ogrodów i dodać osadzenie pnia min. `−0,15..−0,25 m` w głąb gruntu (sink/skirt) oraz regułę walidatora `tools/worldgen/validate/` sprawdzającą prześwit `z_base - z_terrain`.

2. **`tykocin` / `look-narew-portal-s` — Wiszące w powietrzu płyty chodnika mostu na Narwi**
   - *Dowód:* `thumbs/tykocin/High-clear__look-narew-portal-s.jpg`, `sbs/p1_highlight_tykocin_dw671.jpg`.
   - *Generator/plik:* `tools/worldgen/streetscape/truss_bridge.py` (`_footway`, `_pier`, `apply`).
   - *Sugestia:* Dodać pełne ściany skrzydłowe przyczółka (`abutment` / spód płyty chodnika schodzący poniżej nasypu) oraz płynne połączenie chodnika mostu z nasypem/poboczem najazdu i dylatacją na styku bruku z asfaltem.

3. **`tykocin` / `water-oblique-bridge` — 5-piętrowy płaski blok przy Rynku + Z-fighting na chodniku**
   - *Dowód:* `thumbs/tykocin/High-clear__water-oblique-bridge.jpg`, `sbs/p1_highlight_tykocin_dw671.jpg`.
   - *Generator/plik:* `tools/worldgen/buildings.py`, `tools/worldgen/streetscape/typology.py`, `Data/Regions/tykocin/overrides.yaml` (typologia/wysokość budynków) oraz `tools/worldgen/streetscape/pavements.py` / `tools/worldgen/terrain_mesh/conform.py` (kolizja wysokości chodnika z terenem).
   - *Sugestia:* Zweryfikować źródłowe `building:levels` / `height` dla budynków w centrum Tykocina i za mostem (zamiana płaskiego 5-piętrowego klocka i białego bloku za rzeką na adekwatną historyczną/małomiasteczkową bryłę z dachem spadzistym w `overrides.yaml` lub `typology.py`), oraz zwiększyć odsunięcie pionowe / wycięcie terenu pod chodnikiem przy tym budynku, by usunąć Z-fighting.

4. **`knyszyn-w` / `dk65-polna`, `dk65-goniadzka` — Kartonowe ściany kukurydzy i samotne kępki na ściernisku**
   - *Dowód:* `thumbs/knyszyn-w/High-clear__dk65-polna.jpg`, `High-overcast__dk65-polna.jpg`, `High-clear__dk65-goniadzka.jpg`, `sbs/p1_highlight_world.jpg`.
   - *Generator/plik:* `tools/worldgen/streetscape/field_crops.py` (`_maize`, `_maize_edge`, `prune_sparse_chunks`).
   - *Sugestia:* W `_maize_edge` wprowadzić silniejszy szum wysokości (różnica `±0,35 m` na wierzchołkach), losowe wykruszenia na krawędzi łanu i nieregularne nachylenie łodyg zamiast równego „płotu”; usunąć/odfiltrować odosobnione wyspy pojedynczych kępek (`< N` sąsiadów) w obrębie sąsiednich pól bez kukurydzy.

5. **`bialystok-industrial-c` / `cab-view-0-fov55-hud` (`High-overcast`) — Brak cieni kontaktowych / AO pod obiektami**
   - *Dowód:* `thumbs/bialystok-industrial-c/High-overcast__cab-view-0-fov55-hud.jpg`, `sbs/p1_highlight_world.jpg`.
   - *Generator/plik:* `tools/worldgen/streetscape/depot_yard.py` / `yard_wear.py` / `life_cars.py` / `props.py` (spód kontenerów/aut/latarni) oraz ustawienia SSAO / URP renderingu (`game/Assets/_Project/Rendering/`).
   - *Sugestia:* Włączyć lub wzmocnić miękkie SSAO / decale kontaktowego cienia (`contact shadow` / ciemna plama AO pod kołami aut, kontenerami i stopami latarni na kostce/trawie), żeby w pochmurny dzień (`overcast`, brak ostrego cienia słońca) obiekty nie wyglądały jak wklejone.

6. **`bialystok-industrial-c` / `stretch-04`, `g3a-rondo-bie-approach` — Kanciaste bloki żywopłotów `hedge_berberis`**
   - *Dowód:* `thumbs/bialystok-industrial-c/High-clear__stretch-04.jpg`, `High-overcast__stretch-04.jpg`, `High-clear__g3a-rondo-bie-approach.jpg`.
   - *Generator/plik:* `tools/worldgen/streetscape/plantings.py`, `tools/worldgen/streetscape/hedge_textures.py`, `tools/worldgen/streetscape/materials.py` (`hedge_berberis`, `hedge_shell_berberis`, `hedge_sprig_berberis`).
   - *Sugestia:* Złamać profil przekroju żywopłotu (szum na górnej krawędzi i bokach zamiast prostego prostopadłościanu), zwiększyć skalę i liczbę wystających pędów `hedge_sprig_*` oraz nieco rozjaśnić i zróżnicować odcień `hedge_berberis`, by nie tworzył litego brązowego klocka.

---

### Priorytet P2 (jakość i realizm `docs/06` — warto poprawić w fali 15+)

1. **`dk65-07`, `dw671-tykocin-03`, `knyszyn-w` — Szeregowość przydrożnego szczawiu („żołnierzyki”)**
   - *Kadry:* `dk65-07/drive-wood`, `dk65-07/drive-kozince`, `dw671-tykocin-03/cab-view-0-fov55-hud`, `knyszyn-w/route-s1562`, `knyszyn-w/dk65-fields-nw`.
   - *Plik:* `tools/worldgen/streetscape/verge_flora.py` (`_slots`, `_density`, `build`).
   - *Sugestia:* Zastąpić niemal stały krok w `_slots` klastrowaniem (grupy po 3–6 roślin z długimi pustymi przerwami 8–20 m), zwiększyć losowy rozrzut poprzeczny `lat` na skarpę rowu i zmniejszyć udział ciemnych pionowych pędów bezpośrednio przy samej linii asfaltu.

2. **`knyszyn-w` / `dk65-polna` — Fasetkowa skarpa rowu i regularne kępki trawy z czarnymi cieniami**
   - *Kadry:* `knyszyn-w/dk65-polna`, `knyszyn-w/dk65-north-edge-in`.
   - *Plik:* `tools/worldgen/streetscape/verge_flora.py` (`_fol`, `ditch_colours`) i `tools/worldgen/terrain_mesh/conform.py`.
   - *Sugestia:* Rozbić regularne rzędy trawy w rowie na nieregularne kępy oraz rozjaśnić/zmiękczyć bazowe zaciemnienie wierzchołków (`occ`) u nasady kart trawy, by nie dawały czarnych trójkątnych plam w `overcast`.

3. **`tykocin` / `look-tykocin-plaza-se`, `look-tykocin-czarniecki`, `look-tykocin-rynek-s` — Mora kostki, nowoczesne latarnie, plastikowe tuje i korytka**
   - *Plik:* `tools/worldgen/streetscape/pavements.py` + `materials.py` (zmniejszenie kontrastu fugi i poprawa filtrowania/mip kostki chodnikowej), `tools/worldgen/streetscape/tykocin_rynek_0320.py` + `furniture.py` (zastąpienie wysokich drogowych latarni w obrębie Rynku stylizowanymi latarniami lub odsunięcie spod osi pomnika; postarzenie betonowych murków/korytek i czytelniejszy relief tabliczek cokołu), `tools/worldgen/streetscape/small_trees.py` / `plots.py` (zróżnicowanie wysokości/skali/rotacji 5 identycznych tuj).

4. **`dw671-tykocin-03` / `route-s1722`, `route-s0783` — Ząbkowany szew chodnik–podjazd i balonowe drzewka**
   - *Plik:* `tools/worldgen/streetscape/pavements.py` (`retype_sidewalks` — wygładzenie lub krawężnik na przejściu chodnika w podjazd bez schodkowego przycinania siatki), `tools/worldgen/streetscape/small_trees.py` / `vegetation.py` (bardziej ażurowe korony drzewek ozdobnych w ogrodach), `tools/worldgen/streetscape/frontage.py` (kolizje żywopłot–siatka).

5. **`bialystok-industrial-c` / `stretch-02`, `stretch-04`, `edge-east` — Sterylne budynki i jaskrawa plama skarpy**
   - *Plik:* `tools/worldgen/streetscape/facade_kit.py` / `facade_atlas.py` / `buildings_mesh.py` (dodać ciemniejszy cokół przy ziemi, obróbki parapetów/gzymsów i wariację brudu na ścianach hal i wieżowca); `tools/worldgen/streetscape/materials.py` / teren (zlokalizować i przygasić nasycony zielony płat skarpy pod płotem po prawej w `stretch-04`).

6. **Kabina ciężarówki (`cab-view-0-fov55-hud`) — Sterylna szyba przednia i nakładanie przycisku `Klakson`**
   - *Plik:* materiały szkła kabiny i HUD w `game/Assets/_Project/` (dodać bardzo delikatny brud/refleks deski na szybie zgodnie z `docs/06` sekcja 4 oraz odsunąć przycisk `Klakson` poza obrys wyświetlacza przy FOV 55; dopisać delikatny druk na białym kwicie na podszybiu).

7. **`dk65-07` / `drive-wood`, `hv0351-far-e` i `knyszyn-w` / `dk65-goniadzka` — Urwany murek zjazdu i sterylne otoczenie pól/stodoły**
   - *Plik:* `tools/worldgen/roads/` / `furniture.py` (zakończenie murka oporowego przy zjeździe w `drive-wood`), `tools/worldgen/streetscape/field_crops.py` (`_baulks` — drobne krzaki/kamienie/trawa na miedzach między polami), `tools/worldgen/streetscape/plots.py` / `yard_wear.py` (utwardzenie/brud wokół wejść stodół stojących na pustej łące).
