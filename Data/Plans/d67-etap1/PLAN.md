# Etap 1 · DW669 i S8 W przez Jeżewo do Tykocina

Decyzja właściciela z 30 listopada 2026. Punkty odniesienia to siatka ADR 0203, korytarz S8 z ADR 0288, dobór powiatów z ADR 0219, pomiary codex-road-synthesis-s25, codex-road-dw-local-s25 oraz codex-road-s8-west-s25. Migawka OSM z 8 listopada 2026, © OpenStreetMap contributors, ODbL 1.0.

## Korytarze i kolejka

- DW669 prowadzi od ronda w Knyszyńskiej przez Porosły, Bacieczki, Starosielce, Paderewskiego i węzeł Wiadukt na DW678 do Krywlan. Przejazd kontrolny po nowych komórkach ma 7,51 km w kierunku Krywlan, po uwzględnieniu kierunków odcinków PBF. Pętla po pełnej sieci wymaga odbioru łącznic, relacji skrętów i wysokości oznaczonych w OSM jako **maxheight=default**.
- S8 W zaczyna się przy południowej krawędzi **s8-05**. Obejmuje **s8-06…12**, przejazd przez węzeł Jeżewo oraz **dw671-jezewo-01…03** do południowej krawędzi Tykocina. Pomiar źródłowy wykazał 17,29 km nowej osi. W Jeżewie przebieg wraca z **s8-12** do **s8-11** po DW671 i dopiero stamtąd przechodzi do **dw671-jezewo-01**. Arkusz szwów wskazuje oddzielne punkty wejścia i wyjścia węzła. Trasy łączące oznaczyć po budowie w **Data/Streaming/route_links.yaml** po sprawdzeniu połączeń w grafie i położenia pasa.
- Kolejność DW669, potem S8 W. [Kolejka](queue.csv) ma pola fali 18, zależności oraz status. Pola czasów czekają na pomiar. Wzorce z fal 13–14 dają **WORKING_VALUE** 2 h 14 min – 5 h 33 min łącznie na cztery kafle DW669 i 1 h 16 min – 2 h 48 min na dziesięć kafli S8 W/DW671. To przedziały sumy pracy szeregowej z analogów czterech kafli miejskich, pięciu ekspresowych i wiejskich odcinków DK65/DW671, bez pozyskania danych i odbioru. [Punkty szwów i wymagania odbioru](szwy.csv)
- Narożny **dw669-paderewskiego** ma 566 m planowanej trasy. Po buildzie sprawdzić odsunięcie spawnu od obu zapór według ADR 0231 i 0262 oraz dostępność 300 m jazdy przed zestawem. Na wszystkich szwach sprawdzić oba kierunki, w szczególności współrzędne i rzędne pasa, szerokości, kolizję, stan zapór z załadowanym sąsiadem i po jego odłączeniu. Zmianę przekroju lub rzędnej oprzeć na pomiarze i **authored_overrides** według ADR 0275, 0288 i 0319.

## Dane potrzebne przed falą

Zrzut PBF jest w cache, a aktualne okno ekstrakcji 22,60–23,32°E i 53,05–53,50°N obejmuje wszystkie 14 bboxów. Wersja granic PRG w repozytorium obejmuje również pierścienie dalszego otoczenia w promieniu ±4200 m po osiach. Dla rdzeni kafli komplet paczek BDOT10k i LoD2 jest lokalnie w **2002 / 2061**. **2008** jest lokalnie dla otoczenia przy Tykocinie. Dla dalszego otoczenia siedmiu kafli S8/DW671 brakuje trzech paczek powiatu **2013 (wysokomazowiecki)**. Pobrać **2013_GPKG.zip**, LoD2 **2013_gml.zip** i LoD1 2024 **20/2013.zip**. [Kafle i stan paczek](paczki-powiatowe.csv)

Arkusze **1:5000** wyznaczono przestrzennie z bboxów z marginesem **32 m (WORKING_VALUE)**. Dla pozycji ze skorowidzem użyto geometrii lokalnego indeksu, a pozostałe uzyskano z siatki arkuszy z tolerancją **2 m (WORKING_VALUE)**. Metodę sprawdzono na 98/98 godłach z lokalnych skorowidzów. Dla **DO_POZYSKANIA** właściciel potwierdza warstwę, rocznik, adres pobrania i pełne pokrycie w oficjalnym indeksie GUGiK. Zasięgi plików są liczone po bbox rastrów i wymagają kontroli NoData. [Godła z przypisaniem do kafli i rocznikami cache](arkusze.csv) · [Pokrycie lokalne per kafel](pokrycie.csv)

- **NMT 1 m w EPSG:2180 / PL-EVRF2007-NH**. Brak 21 unikalnych godeł, w tym 19 w granicach kafli i 2 wyłącznie w marginesie. Zacząć od sprawdzenia rocznika **2022** na szwach przy Porosłach i Tykocinie oraz **2025** przy S8-05 i Krywlanach, zgodnie z manifestami sąsiadów. Roczniki dla nowych kafli i granica między seriami są **UNVERIFIED**. Przed ustawieniem pinek w **sources.authored.json** potwierdzić całe kafle i wspólną serię po obu stronach szwu albo zmierzyć różnicę wysokości i zaplanować dopasowanie.
- **Ortofoto RGB 0,25 m w EPSG:2180**. Brak 23 unikalnych godeł, w tym 21 w granicach kafli i 2 wyłącznie w marginesie. Wybrać spójny nalot w najtrudniejszych węzłach i ocenić prześwity osobno. Ortofoto jest referencją do geometrii i QA zgodnie z ingestem. NMPT pozostaje źródłem opcjonalnym do obiektów, skarp i osłon zieleni.

## Zlecenia i most Narwi

Dla trasy z zachodu dopuszczać zlecenie baza C → S8 → Jeżewo → DW671 → plac na południowym brzegu w Tykocinie. Droga powrotna ma prowadzić przez DW671 do Jeżewa i po właściwych łącznicach z powrotem na S8. Południowy przyczółek way **96942026** jest przy **(751883,12 E, 600314,14 N)** w EPSG:2180. Lokalizacja placu i wyjazd zestawu są **UNVERIFIED**. Przed udostępnieniem zlecenia zmierzyć wjazd, zawrotkę lub przejazdowy wyjazd przy południowym brzegu i wykluczyć cofanie na DW671.

Dla zestawu powyżej **3,7 m lub 12 t** wykluczyć way **96942026** w obu kierunkach z trasy zlecenia, także przy przeliczeniu po zjechaniu z trasy. Przekroczenie jednego limitu wystarczy. Użyć parametrów zestawu i ścisłego trybu planera, bez **RelaxTruckLimits**, a przy braku dopuszczalnej drogi wstrzymać ofertę. ADR 0307 potwierdza skrajnię 3,7 m i oznacza 12 t jako **WORKING_VALUE**. Bieżące oznakowanie B-18/B-5 wymaga potwierdzenia. Ostrzeżenia GPS i HUD służą kierowcy w jeździe swobodnej. Przegląd Data i kodu Gameplay wykazał istniejący format ograniczeń grafu i presety ładunku, a format ofert zleceń pozostaje do wdrożenia. Niniejsza sekcja stanowi specyfikację do podpięcia przy wdrożeniu ofert.

## Kamery VQA do wykonania po imporcie

Na istniejących kaflach zapisać widok **before** z tej samej pozycji, rozdzielczości, FOV, pogody i kierunku, których użyje **after**. Dla nowego kafla pierwszym **before** jest import przed poprawkami. Kadry obu stron szwu odbierać zarówno lokalnie przy zamknięciu, jak i z sąsiadem w tle według ADR 0353. Każda para obejmuje **High clear** i **High overcast**, z kontrolą PNG obok rzeczywistej referencji. Ustawić kamery z wygenerowanego pasa, a dodatkowe kadry zapisać w **control_cameras_place.authored.json** po sprawdzeniu rzędnych. Pozycje szwów są w **szwy.csv**.

| Scena lub grupa | Kadry i kryteria |
|---|---|
| Knyszyńska, Porosły, Bacieczki | Oko kierowcy na obu wlotach DW669 od ronda i przed szwem E Porosł. Rzut z góry na obie jezdnie, wlot i rozwidlenie. Odbiór przejazdu po właściwym pasie i przez szew. |
| Starosielce, Paderewskiego | Oko kierowcy na wlocie DW676/DW669, pod i nad drogą w wykopie (ways 318134425/318134424), widok skośny na mur oporowy i narożny szew. Sprawdzić skrajnię, bariery i koszt gęstej zabudowy. |
| Wiadukt, Krywlany | Oko kierowcy od DW669 i po obu jezdniach DW678, rzut z góry na łącznice i wiadukty nad torami (644922567/659750151). Sprawdzić skręty, prześwit i połączenie z istniejącym odcinkiem Ciołkowskiego. |
| S8-05…10 | Kabina i widok z góry na szwy obu jezdni, węzeł Rzędziany i MOP Radule. Sprawdzić ciągłość niwelety, linii krawędziowych, pasa dzielącego oraz wjazdu i wyjazdu. |
| S8-11, S8-12, DW671 Jeżewo 01 | Oko kierowcy na zjeździe z S8, na zawrotce i na powrocie przez s8-11 ku DW671. Rzut z góry na oba przecięcia wspólnej krawędzi s8-11/12 i wylot DW671. Przejechać drogę w obie strony bez przeskoku pasa. |
| DW671 Jeżewo 02/03, Tykocin | Kabina na szwie i na wlocie do przyszłego placu, kamera nad placem do oceny zawrotki, osobny kadr kontrolny południowego znaku i istniejąca **top_water_bridge**. Sprawdzić dojazd i odjazd bez przekroczenia mostu. |

Komenda odbioru po zajęciu slotu **heavy** (przykład nowego kafla po imporcie Win64). Foldery zmienić odpowiednio na **before** i **after**. Zmierzyć budżet High na kadrach węzłów, gęstego miasta i szwów. Limit **2 mln** trójkątów najcięższej estymowanej klatki dotyczy istniejącej bramki C. Użycie go dla nowych kafli jest **WORKING_VALUE**. Wydajność nowych kafli pozostaje **UNVERIFIED**.

```powershell
foreach ($lighting in 'clear','overcast') {
    pwsh scripts/visual-qa.ps1 -Scene World_dw669-bacieczki -BuildTarget Win64 -Pc -Tier High -Lighting $lighting -OutputDir "artifacts/codex-etap1-plan-s25/vqa/after/dw669-bacieczki/High-$lighting"
}
```

## Kolejność integracji przez lidera

1. Zweryfikować indeks GUGiK z listą godeł, dołożyć brakujące paczki, sprawdzić NoData oraz przypiąć roczniki NMT na szwach. Ponowić szybkie testy GIS.
2. Gdy skończą się pomiary builda #11, zacząć od DW669 według kolejki. Uruchamiać generację i eksport przez **wgpy.cmd**. Przed build_world lub Unity zająć **pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-etap1-plan-s25**, prace wykonywać szeregowo i zwolnić **-Release** po zakończeniu. Na zatwierdzonych danych kolejność to build_region, build_world, export-route, import Win64. W razie braku wymaganych danych zatrzymać dany kafel i wznowić po uzupełnieniu.
3. Zmierzyć i uzupełnić linki, odświeżyć graf oraz wpisać zaimportowane regiony do katalogu. Po odbiorze VQA i przejazdów uruchomić próbny build z **-RegionsFile Data/build_regions.d67-etap1.json**. Zestaw zawiera bazę d67-full i 14 identyfikatorów etapu. W czasie planowania te identyfikatory nie są jeszcze dostępne w katalogu gry.
