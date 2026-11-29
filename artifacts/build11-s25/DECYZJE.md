# Decyzje właściciela po pomiarach buildu #11

Wszystkie poniższe progi mają status `WORKING_VALUE`. Rekomendacja z RTX 5070 dotyczy emulacji. Klasę sprzętu minimalnego potwierdzi pomiar na HD 630 / GTX 660. Wynik liczbowy i akceptację widoku zapisujemy osobno.

Z katalogu repozytorium, po `measure.ps1 -Steps Measure,Summary`:

```powershell
uv run --no-project python artifacts/build11-s25/decisions.py artifacts/build11-s25/results
# Gdy raporty #10 są dostępne, dołącz odniesienie dla High:
uv run --no-project python artifacts/build11-s25/decisions.py artifacts/build11-s25/results --baseline10 artifacts/full-build-10-s24/evidence
```

Dane podstawowe to `results/runs/<id>/pc-report.json` i towarzyszące `pc-metrics-meta.json`. Podaj własny `results`, jeśli wykorzystano `-OutDir`. `summary.csv` ułatwia przegląd macierzy. `p1 FPS` w skrypcie to `1000 / frame_ms.p99`. Dla Low/30 próg 30 FPS oceniamy z tolerancją pomiaru przez `frame_ms.p50 ≤ 33,4 ms` i `p95 ≤ 36 ms`, a `p99` pokazuje najwolniejsze klatki. Suma p95 CPU i p95 GPU to przybliżenie zapasu, liczone z dwóch osobnych rozkładów. Dodatnia różnica w parach ON/OFF oznacza koszt ON. Porównuj w tej samej rozdzielczości, na tym samym PC i API. Otwórz PNG każdej decyzji w clear i overcast, z tej samej pozycji przed/po. W Low dodaj przejazd przez miejsce zmiany LOD.

## 1. Budżet miasta · A / B / C

W A miasto wygląda jak teraz, a B upraszcza odległe budynki i wcześniej ukrywa drobne elementy przy ulicach, żeby jazda przez gęste dzielnice była płynniejsza. C dodaje kontrolę budżetu według typu dla wszystkich 54 kafli, z obrazem takim jak w A.

- **Dane.** `city-*-high60`, `city-*-low30` i `cab-*` z §4B. Porównaj `tris.p95`, `draw_calls.p95`, `frame_ms.p50/p95`, `cpu_main_ms.p95` i `gpu_ms.p95` z `industrial-c` w tym samym trybie. Wygoda ma tylko kamerę QA. Kabinę z lusterkami ocenia m.in. `cab-bojary-high60`. `ab-cardedge-on/off` na Maczka to wskazówka do B0, czyli ograniczenia zasięgu kart liści.
- **Próg.** A + C, gdy wszystkie wymagane wyniki mieszczą się w High do 6 mln tris i 2500 DC (2800 dla Bojar i Wygody), a na RTX 5070 suma p95 CPU/GPU wynosi ≤ 4,0 ms. Na GTX 1070/1660 wymagamy p95 klatki ≤ 16,7 ms i GPU ≤ 12,5 ms. W Low wymagamy ≤ 2 mln tris, ≤ 1600 DC, p50 ≤ 33,4 ms i p95 ≤ 36 ms. B + C, gdy High przekracza 6 mln tris, 2800 DC w Bojarach/Wygodzie lub 4000 DC gdzie indziej, 4,5 ms sumy na RTX 5070 albo 13,5 ms GPU / 18,5 ms klatki na GTX 1070/1660, lub gdy Low przekracza 2 mln tris, 2000 DC albo 36 ms p95. Zacznij od B3 (mniej odległych elementów ulic i działek) i B1 (uproszczone kwartały). W przedziale między progami powtórz pomiar. A przy jawnym przekroczeniu jest wyłącznie tymczasowym stanem do kolejnego pomiaru.
- **Kadr.** Bojary z kabiny przy `route_s=612`, High, z lusterkami i frontami ulicy. Dodaj Wygodę z `roundabout_01_above` jako widok potencjalnego wąskiego gardła.

Źródła [README §4B i §5A](README.md), [ADR 0282](../../docs/adr/0282-lod-gestych-kafli-miejskich.md), `artifacts/codex-city-budget-s25/WYNIKI.md`.

## 2. PC Low · A / B / C

A zachowuje detal i drogę widoczne najdalej, B wcześniej upraszcza widok, a C skraca zasięg na tyle, że linie i jezdnia mogą zauważalnie pojawiać się podczas jazdy. W zamian lżejsze warianty mogą dać stabilniejsze 30 FPS.

- **Dane.** Wariant A `1,0 / 1500 m` to `city-bialystok-wygoda-low30`, `cab-bojary-low30` i `city-bialystok-mickiewicza-low30`. Warianty B `0,75 / 1200 m` i C `0,5 / 900 m` zmierz przez `pc-metrics.ps1 -Extra ...` według §5C do `results/ab-low/{wygoda,bojary-cab,mickiewicza}-{B,C}/pc-report.json`. Dla Mickiewicza użyj `-Scene bialystok-mickiewicza` i dodaj `qacam=roundabout_03_above` przed flagami wariantu. Zachowaj `-WindowMode borderless` i parametry pomiaru A, w tym czas i rozgrzewkę.
- **Próg.** Zostaw A przy ≤ 1,5 mln tris (w kabinie ≤ 2 mln), ≤ 1600 DC, p50 ≤ 33,4 ms i p95 ≤ 36 ms. Na RTX 5070 dodatkowo suma p95 CPU/GPU ≤ 3,0 ms. Gdy A przekracza te cele, wybierz B po pomiarze ≤ 1,5 mln / 1600 DC w trzech kadrach, spełnieniu progów czasu i akceptacji pojawiania się drogi. Jeżeli B przekracza 2 mln / 2000 DC lub p95 > 36 ms, C jest kandydatem przy ≤ 2 mln / 2000 DC, spełnieniu progów czasu i akceptacji obrazu. Gdy C odpada wizualnie, wróć do B i przetestuj odchudzenie miasta B3+B1. Pośredni wynik B wymaga powtórki lub pracy nad miastem.
- **Kadr.** Bojary przy `route_s=612`, Low, trzy warianty z kabiny. W krótkim przejeździe sprawdź, czy kreski na jezdni i dalszy odcinek drogi pojawiają się skokowo. High clear/overcast stanowi punkt odniesienia.

Źródła [README §5C](README.md), [ADR 0269](../../docs/adr/0269-tiery-grafiki-pc.md), `artifacts/agy-pc-low-tier-s25/WYNIKI.md`.

## 3. Daleki plan · A / B1 / B2 / C

A zachowuje gęstszy, zróżnicowany skraj lasu. B1 usuwa kępki drzew na końcach odcinków lasu, B2 zostawia rzadsze kępki i pojedyncze wysokie drzewa, a C zachowuje obraz A i odkłada decyzję o cięciu do pomiaru.

- **Dane.** `ab-farring-on/off` lub komplet `ab-unc-farring-on/off` w `knyszyn-w` i `ref-{knyszyn-w,dk65-07}-high60` vs `pc-b10-{knw,dk6507}-on/pc-report.json`. Odczytaj GPU/klatkę p95, tris i DC p95. A/B przełącza cały mechanizm pierścienia z ADR 0354. Do potwierdzenia, że koszt pochodzi ze skraju lasu, potrzebna jest izolacja wariantów geometrii przy włączonym pierścieniu.
- **Próg.** Jeżeli GPU ON−OFF ≤ 0,4 ms, ON mieści się w High (≤ 6 mln tris, ≤ 4000 DC, klatka p95 ≤ 18,5 ms), a porównywalne przebiegi #10 nie wykazują wzrostu tris/DC ani wzrostu GPU powyżej 0,3 ms (GTX) / 0,1 ms (RTX), zostaw A. C przy brakującej porównywalnej bazie lub wyniku granicznym. Powyżej 0,5 ms (GTX) / 0,2 ms (RTX) wzrostu GPU w porównywalnym lesie lub w parze pierścienia poproś o izolację lasu. W parze pierścienia stosuj wyższy próg, gdy nakłada się na zakres akceptacji ≤ 0,4 ms. Po potwierdzeniu kosztu lasu zacznij od B2. Jeżeli po B2 GPU dalej przekracza 13,5 ms lub klatka 18,5 ms p95, albo właściciel odrzuca kępki na załamaniach skraju, sprawdź B1. Jeżeli koszt pochodzi z przycinania pierścienia, otwórz zadanie dla shadera.
- **Kadr.** `knyszyn-w / edge-north` ze streamingiem i `dk65-07 / drive-kozince`, High. Pokaż ciągłość horyzontu przy granicy kafla i sylwetę lasu. Pierwszy kadr porównaj z pierścieniem włączonym i wyłączonym, drugi między wariantami geometrii lasu.

Źródła [README §5B](README.md), [ADR 0334](../../docs/adr/0334-mozaika-upraw-lata-miedze.md), [ADR 0354](../../docs/adr/0354-daleki-plan-pierscien-za-wczytanymi-kaflami.md), `artifacts/agy-farfield-budget-s25/WYNIKI.md`.

## 4. VRAM impostorów na High

High używa mniejszej wersji tekstur dalekich koron, co oszczędza pamięć karty. Gracz może zauważyć miększą sylwetę lub migotanie drzew w oddali.

- **Dane.** Szczyt `metrics.process.gpu_dedicated_mb.peak`, pomocniczo `gpu_shared_mb.peak` i `frame_ms.p99`. Użyj `ref-dk65-07-high60` i `ref-knyszyn-w-high60` do oceny zapasu. Do porównania obrazu i całego procesu zmierz osobno High i Ultra w `results/ab-impostor/{kozince-high60,kozince-ultra60}/pc-report.json` tym samym EXE, `dk65-07`, `qacam=drive-kozince,lighting=clear`, 1080p/60, bez `-Class` dla Ultra w 1080p. Audyt grupy `TreeImpostorAlbedo` ma potwierdzić mip 2048 × 512 na High i 4096 × 1024 na Ultra dla źródła 4096 × 1024. Porównanie dwóch tierów obejmuje również inne ustawienia. Oszczędność samych atlasów wymaga odczytu alokacji grupy lub dwóch przebiegów High z jedyną różnicą w limicie mipów.
- **Próg.** Zostaw ograniczenie, gdy szczyt High ≤ 5120 MB i dalekie korony przechodzą odbiór. Powyżej 5120 MB diagnozuj alokacje High przed zmianą atlasów. Gdy High jest wizualnie za miękki albo migocze, oceń pełny mip w izolacji i dopuść go dopiero po wyniku High ≤ 5120 MB oraz odbiorze przejazdu.
- **Kadr.** `dk65-07 / drive-kozince` w High i Ultra z wycinkiem najdalszych koron w tej samej skali, do tego przejazd przez przełączenie LOD.

Źródła [README, odbiór w playerze pkt 8–9](README.md), [ADR 0023](../../docs/adr/0023-forest-lit-impostors-and-route-signs.md), [ADR 0136](../../docs/adr/0136-a16-gpu-regression-impostor-trim.md), [budżety PC](../../tools/pcperf/budgets/pc-budgets.json).

## 5. Tekstury lusterek klasy II na High

Większa tekstura poprawia czytelność pasów, krawędzi naczepy i obiektów za ciężarówką. Zmniejszenie progu może odzyskać czas klatki podczas jazdy po mieście, z potencjalną utratą ostrości.

- **Dane.** `ab-mirror-floor-on/off` lub komplet `ab-unc-mirror-floor-on/off`. `rq_mirror_main=0` usuwa minimalny rozmiar klasy II, a oba lusterka nadal działają. Zapisz rzeczywisty rozmiar RT obu przebiegów i porównaj GPU/CPU p95, p95 klatki, DC i tris. `cab-bojary-high60` daje kontekst budżetu jazdy.
- **Próg.** Przy oszczędności > 1,5 ms GPU lub CPU na GTX 1070/1660 albo > 25% GPU lub CPU na tej samej maszynie przetestuj niższy próg z ADR 0340 (384 × 768 minimum, ok. 384 × 864 dla szkła 0,445). Przy mniejszym koszcie i CPU/GPU w budżecie zostaw próg po potwierdzeniu poprawy czytelności. Przy przekroczeniu 18,5 ms p95 w parze limitowanej High/60 zbadaj ciasny budżet i potwierdź koszt bez limitu. Do akceptacji wystarczy widoczny zysk podczas manewru i zgodność z budżetem.
- **Kadr.** `bialystok-bojary / route_s=612`, High, kabina z okienkami. Pokaż osobno wycinek lewego i prawego szkła w skali 1:1 i manewr cofania z widoczną krawędzią naczepy oraz pasem jezdni.

Źródła [README §4C](README.md), [ADR 0340, dopisek 2](../../docs/adr/0340-lusterka-okienka-szklo-w-obudowie-kurz-slizgowy.md), [ADR 0342](../../docs/adr/0342-lusterka-pc-msaa-rozdzielczosc-okienka-cienie.md).
