# ADR 0052: kamera kabiny na punkcie oczu kierowcy (H-point + 0,635 m), ruch głowy w granicach szyi

Status: przyjęty (2026-11-10). Źródło zadania: HANDOVER "Następne kroki" pkt 7.

## Kontekst
Kamera kabiny (`Game.Cameras.CameraRig`, tryb Cab) jest dzieckiem `DriverEyePoint` na pivocie zawieszenia kabiny
(`VehicleVisuals.cabPivot`), więc już podąża za resorowaną kabiną, nie za ramą. Brakowało: jawnych danych H-point,
testu zależności oko–H-point, granic ruchu głowy opartych na szyi (stare: yaw ±130°, pitch −35/+25°) oraz obrotu
wokół osi szyi zamiast wokół oka.

## Decyzja
- **Dane** (`art-source/truck/dims.json`, lustro w `TractorDimensions`, sprawdzane przez `ReadAndCheckDims` + test):
  `driver_h_point_m` = (−0,55; 0,45; 1,865) WORKING_VALUE (wysokość R-point), `driver_eye_above_h_point_m` = 0,635 m
  SOURCED (UNECE R46: punkty okularowe kierowcy 635 mm pionowo nad R-point). Manifest wnętrza (`H_POINT`, `EYE_POINT`)
  zgadza się co do 2 mm (test). Oko = H + (0; 0,635; 0) w ramie kabiny, nie zmieniono geometrii wnętrza ani sightline.
- Porównanie z SAE J941, dodatek E dla ciężarówek, opisano w dopisku B-069. `headMaxOffset` 0,04 m (×1,5 twardy limit)
  pozostaje parametrem ruchu głowy **WORKING_VALUE**. Eyellipse opisuje rozkład położeń oczu w populacji.
- `Game.Cameras.DriverHead` (czysta matematyka): yaw ±90°, pitch w dół 50° / w górę 55° względem spojrzenia
  spoczynkowego 6° w dół (= kamera kontrolna `cab-driver`), oś szyi 0,11 m pod i 0,09 m za okiem — wszystko
  WORKING_VALUE (typowe zakresy ruchu szyi: rotacja ~70–90°, zgięcie 45–60°, wyprost 50–70°; nie mierzone).
  W pozie spoczynkowej kamera leży dokładnie w `DriverEyePoint`; przy rozglądaniu oko przesuwa się o paralaksę szyi.
- Prefab: marker `DriverHPoint` pod `cabPivot` (z `H_POINT` manifestu wnętrza), do testów.
- Testy: `DriverSeatCameraTests` (EditMode: wymiary, manifest, poza spoczynkowa, kabina przechylona, limity szyi,
  powrót), `TraktTruckRigTests` (PlayMode: eye − H = 0,635 m na prefabie).

## Konsekwencje / otwarte
- Spoczynkowy pitch zmieniony 7° → 6° (jedna stała dla gry i kamer kontrolnych).
- Żyroskop steruje kierownicą.
- D90 i ADR 0294 ujednoliciły domyślne FOV gry i kamery QA `cab-driver` na 70° w pionie.

## Dopisek B-069 (s25)

**Wynik offline.** Położenie spoczynkowe zachowuje punkt okularowy R46. Z modelu SAE dla ciężarówek otrzymano
roboczy środek oczu 88,5 mm do przodu i 4,6 mm niżej w scenariuszu 50:50, 17°. Współrzędne punktu R i zakres
regulacji fotela nie były mierzone, więc wynik SAE ma status **WORKING_VALUE**.

### Punkty i skala

A2/Blender ma początek pod osią przednią i osie X w prawo, Y do przodu, Z w górę. Unity ma początek pod osią tylną
i osie X w prawo, Y w górę, Z do przodu. Transformacja w metrach to `(x, z, y + 3,700)`. Rama miejscowa kabiny odejmuje
`CAB_MOUNT_REF = (0; 1,150; 3,925)` w Unity. W SAE X rośnie do tyłu, Y w prawo, Z w górę. Przeliczenie przyrostów
SAE w mm na Unity w m to `(ΔY, ΔZ, −ΔX) / 1000`.

| Punkt (m) | A2/Blender | Unity pojazdu | Unity lokalnie w kabinie |
|---|---|---|---|
| R, modelowy `H_POINT` | (−0,550; 0,450; 1,865) | (−0,550; 1,865; 4,150) | (−0,550; 0,715; 0,225) |
| `EYE_POINT` i kamera w spoczynku | (−0,550; 0,450; 2,500) | (−0,550; 2,500; 4,150) | (−0,550; 1,350; 0,225) |
| R46 lewe oko | (−0,5825; 0,450; 2,500) | (−0,5825; 2,500; 4,150) | (−0,5825; 1,350; 0,225) |
| R46 prawe oko | (−0,5175; 0,450; 2,500) | (−0,5175; 2,500; 4,150) | (−0,5175; 1,350; 0,225) |
| Środek kierownicy | (−0,550; 0,875; 2,120) | (−0,550; 2,120; 4,575) | (−0,550; 0,970; 0,650) |
| Pięta, przecięcie płaszczyzny gazu z podłogą | (−0,315; 1,090; 1,400) | (−0,315; 1,400; 4,790) | (−0,315; 0,250; 0,865) |
| ATRP, scenariusz 50:50 | (−0,550; 0,498; 1,865) | (−0,550; 1,865; 4,198) | (−0,550; 0,715; 0,273) |
| Środek oczu SAE, 50:50 i 17° | (−0,550; 0,538; 2,495) | (−0,550; 2,495; 4,238) | (−0,550; 1,345; 0,313) |

Margines porównania danych w skrypcie offline to 0,01 mm. R, oko i środek kierownicy z manifestu wnętrza
sprawdzono na LOD0–LOD2. Punkt oka z manifestu zewnętrza LOD0 trafia do `DriverEyePoint` pod zawieszeniem kabiny.
`CameraRig` transformuje przez ten marker przesunięcie z `DriverHead.LocalEyePosition`, które w spoczynku wynosi zero.
Domyślne 70° w pionie i spoczynkowe 6° w dół odtworzono w Blenderze (102,45° poziomo dla 16:9). Do kontroli D90
w Unity służy `cab-driver`, a w DrivingLab wariant `cab-view-b-fov70-hud`.

### Źródła i niepewność

- R46, rew. 4, §12.1 i zał. 8, określa parę punktów 65 mm od siebie, 635 mm nad konstrukcyjnym R. `H_POINT` w grze
  reprezentuje założony punkt R. H w procedurze normowej wyznacza się na fizycznym fotelu. [UNECE R46 Rev. 4](https://www.unece.org/fileadmin/DAM/trans/main/wp29/wp29regs/R046r4e.pdf)
- SAE J941_201003 (marzec 2010), dodatek E, rys. E1 i równania E1–E8, daje położenie dwóch środków (rozstaw 65 mm) jako
  funkcję ATRP, kąta tułowia A40 i składu populacji. Tabela E1 opisuje obwiednie styczne 95/99 i ich zależność od
  skoku fotela TL23. Klasa B nie definiuje punktów szyi P ani kierunkowych punktów E. [SAE J941_201003](https://doi.org/10.4271/J941_201003)
- SAE J1516 DEC1998, §3.4 i §6.2, użyto do oszacowania ATRP w poziomej płaszczyźnie modelowego punktu R. Model daje
  H30 = 465 mm (zakres metody 405–530 mm), średnicę 470 mm po osi obręczy i gaz podłogowy. Przecięcie płaszczyzny gazu
  z podłogą zastępuje pomiar pięty manekinem, a pochylenie siatki oparcia 17° zastępuje A40. Brakuje zweryfikowanego
  toru H-point i skoku TL23, więc położenie ATRP oraz przynależność do obwiedni TRAKT-a pozostają **UNVERIFIED**.
  [SAE J1516 DEC1998](https://doi.org/10.4271/J1516_199812)

Próba czułości dla trzech miksów z dodatku E i przyjętego zakresu A40 12–22° daje różnice względem oka gry od
−16,8 do +151,9 mm do przodu i od −22,5 do +22,5 mm w górę. Przy 17° wszystkie trzy środki są 44,4–88,5 mm
do przodu i od −4,6 do +1,6 mm w pionie. To zakres scenariuszy modelowych, bez niepewności położenia toru fotela.
Wynik nie uzasadnia przeniesienia kamery gry do konkretnego środka eyellipse.
