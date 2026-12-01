# Przegląd kodu hero assetów · 1 grudnia 2026

Punkt odniesienia `264f10923`. Sprawdziłem Radule, Grajewo, Korycin, monaster i most DW676 w Supraślu, Bokiny oraz most drogowy i kratownice kolejowe w Osowcu. Ścieżki remizy, Kwadrat Parku, wiaduktu Bieżeństwa i Tykocina posłużyły do sprawdzenia zgodności ze starszymi kontraktami.

| Priorytet | Liczba | Wynik |
|---|---:|---|
| P0 | 0 | Brak stwierdzonego blokera jazdy na obecnych danych. |
| P1 | 1 | Import może przyjąć kafel z niewidocznym budynkiem i pozostawioną kolizją. |
| P2 | 4 | Kolizja muru, dodatkowe części obrysu, sprzeczne rejestracje, niewystarczający test produkcyjnego wiązania materiałów. |
| P3 | 2 | Powielony kontrakt eksportu/LOD i niejednoznaczna instrukcja odbudowy. |

## P1 · Brak prototypu hero przepuszcza dziurę po bryle regułowej

[hero_building.py:150](../../../tools/worldgen/streetscape/hero_building.py#L150) sprawdza pliki przed generacją, w tym SHA GLB. [stage.py:127](../../../tools/worldgen/streetscape/stage.py#L127) przekazuje cele do [buildings_mesh.py:2097](../../../tools/worldgen/streetscape/buildings_mesh.py#L2097), który wycina oba warianty renderowania i zwykle zostawia pryzmę kolizji. Kafel można jednak importować osobno, z innym zestawem plików biblioteki. [InstanceImporter.cs:213](../../../game/Assets/_Project/World/Import/InstanceImporter.cs#L213) wybiera pierwszą bibliotekę zawierającą nazwę, a przy braku węzła zapisuje ostrzeżenie i pomija wiersz. Zwykła bryła w kaflu już wtedy nie istnieje. Brak pliku lub brak oczekiwanego węzła w poprawnym GLB może więc dać niewidoczny budynek z kolizją i zakończony import. W bramie Supraśla może pozostać sama autorska kolizja portalu. Osobna ścieżka błędu dotyczy uszkodzonego GLB: importer ładuje wszystkie pliki pod `landmarks/` z góry i może przerwać import także kafla, który pliku nie używa.

Wniosek z przepływu kodu. Wszystkie 13 GLB z obecnego zestawu mają zgodne SHA, więc nie stwierdziłem tego stanu na sprawdzonych danych. Przed zapisem importu zweryfikować prototypy wymagane przez dany kafel, ich jednoznaczne źródło, SHA i ciąg LOD. Dla niekompletnego kafla zakończyć import przed publikacją zasobów z komunikatem wskazującym kafel, override i plik do odtworzenia. Dołożyć regresje brakującego węzła, dwóch bibliotek z tą samą nazwą oraz uszkodzonej biblioteki spoza danego kafla. Pełny przebieg importu wadliwej paczki pozostaje `UNVERIFIED`.

## P2 · Kolizja ogrodzenia Grajewa nie pokrywa podmurówki i filarów

Podmurówka ma w modelu 0,40 m szerokości, a filary 0,56 m w poprzek ich lokalnej osi. Wspólny emiter daje Grajewu kolizję szerokości 0,10 m i obejmuje nią oś ogrodzenia. W próbie na pierwszym przęśle z zapisanych danych punkt 0,04 m od osi miał kolizję, a punkt 0,15 m był już poza nią, choć leżał w podmurówce. Otwarte skrzydła są emitowane jako osobna geometria w High i pozostają poza tym emiterem kolizji. Wymaganie kolizji skrzydeł trzeba ustalić według ich położenia w strefie ruchu. [grajewo_fence.py:38](../../../tools/worldgen/streetscape/grajewo_fence.py#L38) · [hero_building.py:341](../../../tools/worldgen/streetscape/hero_building.py#L341) · [hero_building.py:369](../../../tools/worldgen/streetscape/hero_building.py#L369).

Wyprowadzić kolizję podmurówki i filarów z przekroju profilu. Regresja powinna badać kilka przekrojów przęseł, koniec muru i użyteczną szerokość otworu. Obecna asercja sprawdza pojedynczy punkt w środku bramy i liczbę pudełek większą od zera. [test_grajewo_hero.py:57](../../../tests/gis/test_grajewo_hero.py#L57).

## P2 · Walidacja jednej części BDOT wycina wszystkie części tego samego ID

[hero_building.py:213](../../../tools/worldgen/streetscape/hero_building.py#L213) bierze wyłącznie pierwszy zewnętrzny pierścień. [buildings_mesh.py:1704](../../../tools/worldgen/streetscape/buildings_mesh.py#L1704) iteruje po składowych, ale każdej nadaje status hero według wspólnego ID obiektu. W próbie z dopisaną drugą rozłączną częścią BDOT walidacja Grajewa przeszła i obie części dostały `hero_asset`. `BM.build` pomija wtedy ich render. Dla portalu dodatkowa część straciłaby też kolizję regułową. Odtworzone na danych zmodyfikowanych w pamięci. Skutek na aktualnej produkcyjnej geometrii BDOT pozostaje `UNVERIFIED`.

Związać claim z konkretną częścią i jej pełną geometrią (zewnętrzny pierścień i otwory) albo jawnie raportować `stale` dla nieobsługiwanej topologii. Test ma sprawdzać, czy druga część pozostaje w obu warstwach i ma kolizję. Dodać osobny przypadek otworu w pierścieniu. [hero_building.py:162](../../../tools/worldgen/streetscape/hero_building.py#L162).

## P2 · Duplikat przepuszcza dwie instancje, a złożenie reguł ma dwie kolejności pierwszeństwa

W obecnych override czterech kafli z GLB wynik to 0 powtórzonych celów BDOT. W próbie zadeklarowanie kościoła w Grajewie drugi raz pod innym ID dało jeden cel w `targets()` i dwie instancje w tych samych współrzędnych. Ta sama pętla drugi raz dopisała mur i kolizję. Osobny konflikt jest możliwy przy złożeniu z `lod2_shell`: [buildings_mesh.py:2091](../../../tools/worldgen/streetscape/buildings_mesh.py#L2091) obsługuje tę regułę przed `hero_asset`, ale [stage.py:504](../../../tools/worldgen/streetscape/stage.py#L504) nadal emituje instancję. Dla mostów [build_world.py:1148](../../../tools/worldgen/roads/build_world.py#L1148) oblicza osobno własność przez trzy rodzaje override. Na obejrzanych obecnych rejestracjach nie znalazłem złożonych w ten sposób konkurencyjnych zastępstw.

W planie zatwierdzać jednego właściciela zastąpienia danej części budynku lub biegu mostu. Współistnienie `bridge_style` z override konstrukcji jest zamierzone. Dopiero zatwierdzony właściciel powinien ciąć geometrię i emitować nową. Dodać testy podwójnego wpisu, `hero_building + lod2_shell` i nakładających się zastępstw konstrukcji. [hero_building.py:251](../../../tools/worldgen/streetscape/hero_building.py#L251) · [hero_building.py:333](../../../tools/worldgen/streetscape/hero_building.py#L333).

## P2 · Test importera przepuszcza regresję wiązania materiałów hero

[HeroLandmarkImportTests.cs:43](../../../game/Assets/_Project/Tests/EditMode/HeroLandmarkImportTests.cs#L43) tworzy pusty `RegionImporter.Result` i wywołuje importer instancji bez manifestu. Asercje sprawdzają prototypy, liczbę LOD, progi i maskę cieni. Produkcyjnie `ProtoMaterial` rozwiązuje PBR i użycie UV w metrach przez `r.Materials` oraz `r.MaterialDefs`. Bez nich importer korzysta z uproszczonego materiału z GLB. Audyt plików wykazał 0 brakujących definicji, 0 różnic list materiałów wobec meta i zgodne liczby trójkątów. Sam test EditMode przejdzie jednak przy regresji tworzenia materiału z manifestu, w tym przy utracie UV1 zacieków Grajewa. [InstanceImporter.cs:253](../../../game/Assets/_Project/World/Import/InstanceImporter.cs#L253) · [InstanceImporter.cs:668](../../../game/Assets/_Project/World/Import/InstanceImporter.cs#L668).

Użyć minimalnego manifestu w teście z jedną fasadą Grajewa (UV1) i jednym materiałem Supraśla (PBR, UV0). Sprawdzić shader, sloty podsiatek obu LOD, kanały UV oraz maskę cieni. Dodać GIS porównujący listę prymitywów GLB z manifestem i metadanymi. Test ogrodzenia Korycina kontroluje materiały jego warstw statycznych i powinien zachować ten osobny zakres.

## P3 · Powielone części eksportu i polityki LOD

`make_grajewo_church.py`, `make_korycin.py` i `make_suprasl.py` importują `SurfaceMesh` oraz symbole pomocnicze z wykonywalnego generatora Radul. Każdy buduje pętlę GLB, liczy budżet, nadaje sufiksy i zapisuje dwa skróty. Starsze generatory remizy, hali i wiaduktu mają zbliżone klasy `MB` z odmienną obsługą atlasów, UV i segmentów. Z kolei reguły odległości są zapisane ręcznie w [build_world.py:1535](../../../tools/worldgen/roads/build_world.py#L1535) i [InstanceImporter.cs:124](../../../game/Assets/_Project/World/Import/InstanceImporter.cs#L124). Supraśl ma osobny warunek przed ogólną regułą `*_gate`, więc jego brama aktualnie dostaje poprawne 95/310/20 000 m. Testy rozdzielone między dwa języki mogą przeoczyć zmianę drugiej kopii. [make_grajewo_church.py:393](../../../tools/blender/world/landmarks/make_grajewo_church.py#L393) · [make_korycin.py:359](../../../tools/blender/world/landmarks/make_korycin.py#L359) · [make_suprasl.py:558](../../../tools/blender/world/landmarks/make_suprasl.py#L558).

## P3 · Instrukcja odbudowy obejmuje inny wariant kontraktu

Docstring i ścieżka CLI [hero_building.py:389](../../../tools/worldgen/streetscape/hero_building.py#L389) opisują spec i automatyczną odbudowę. Tak działa remiza. Dla `terrain_independent` i `hero_prop` sprawdzane są wymiary, geometria i skrót GLB. Przy rozbieżności `plan()` dopisuje powód, ale wpis nie wskazuje generatora potrzebnego dla danego assetu. Dokumentacja powinna opisać oba kontrakty, a diagnostyka wymienić generator i plik wejściowy. [hero_building.py:221](../../../tools/worldgen/streetscape/hero_building.py#L221).

## Propozycja refaktoryzacji

1. **Wspólny eksport GLB dla ostatnich generatorów.** Wydzielić `SurfaceMesh`, transformację osi i kod publikacji z `make_radule_church.py`. Funkcja eksportu przyjmuje gotowe prymitywy na LOD, budżety, metadane źródłowe i ścieżkę wyjściową. Architektura, UV1, atlas, krzywizny i detale pozostają własnością generatorów. Dla remizy, hali i wiaduktu zacząć od wspólnej walidacji wyników, ponieważ mają różne formaty segmentów i kanałów. Porównać węzły, trójkąty, materiały i skróty tych samych wejść przed wdrożeniem.
2. **Profil ogrodzenia planuje scenę i kolizję.** Wspólnie próbkować linię, otwory i działki ochronne. Profil przekazuje do emitera zestaw ścian, przęseł, filarów i ich obwiednie. Geometrię z oryginalnego GLB remizy obsłużyć przez istniejący profil spec; Grajewo, Korycin i Supraśl przez ich źródłowe profile. Sprawdzać zgodność obu warstw, oddzielną kolizję i wycinanie ogrodzenia regułowego na złożonym wycinku.
3. **Manifest użytych prototypów z jednym kontraktem.** Eksporter świata zapisuje użyte prototypy, wymagane pliki/SHA, progi, maskę cieni, materiały i jawne oczekiwane LOD. Pythonowy budżet i Unity używają tych samych danych. Starsze kafle bez pola korzystają z obecnej polityki. Weryfikacja nowego formatu ma poprzedzać modyfikację zasobów importu. Najpierw test błędu i równoważności 13 obecnych prototypów, potem przeniesienie starszych rodzin.
4. **Jawne zastępstwa w planie.** Rozstrzygać kolizje właścicieli przed maskowaniem budynków, ogrodzeń i podpór. Dopisać do QA osobno wynik renderu, kolizji i zastosowania reguły. Dla nowego profilu wymagane są przypadki skutecznego zastąpienia, powrotu do reguły oraz pustego otworu.

## Zgodność z ADR i stan weryfikacji

- ADR 0070/0116. Ścieżka przyjmuje poprawny asset przed wycięciem, zachowuje maskę budynku i stosuje źródłowe dane umiejscowienia. Kontrola SHA potwierdzona na 13 GLB. Dwa wyjątki od domyślnej pryzmy to otwarty przejazd Supraśla i niezależny `hero_prop` placu. P1 dotyczy późniejszego, osobnego importu.
- ADR 0067/0119/0320 i drafty Bokin, Biebrzy oraz Supraśla. Zastępstwa mostów korzystają z istniejącej niwelety i zostawiają siatkę jezdni oraz jej kolizję. Dodatkowa geometria siedzi w dwóch warstwach. Obejrzane wycinki pokazują zachowane sylwetki i jezdnię. Kolizja, szwy i brak duplikacji w pełnych kaflach pozostają `UNVERIFIED`.
- ADR 0071. Hala ma osobny plan segmentów, maskę cieni i kanały atlasu. Regresje hali i wiaduktu przeszły razem z nowymi przypadkami.
- 120/120 GIS w tym cztery wymagane bramki budżetowe. Suma trójkątów 13 GLB po warstwach to 27 895 / 7 717 / 717. To suma bibliotek bez statycznych murów i mostów, więc nie jest kosztem klatki.
- Obejrzano zachowane 36 klatek na 9 planszach High clear i overcast. Lewa kolumna to przed wcześniejszymi poprawkami, prawa po. U góry clear, u dołu overcast. Kadry pokazują zmianę arkad i latarni w Grajewie, obróbek Korycina, portalu Supraśla i powierzchni mostów. Porównanie cieni kierunkowych i ocena kolizji wymagają osobnych prób. Logi, spis źródłowych klatek i skrypt pomiarowy są w `artifacts/codex-review-heroes-s25/`.
