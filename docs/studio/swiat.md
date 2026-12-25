# Dział: świat

Stan: 26.12.2026. Podstawa: zrzuty `docs/studio/zrzuty/` (build #13), dane drogowe, siatki kafli i ortofotomapa GUGiK z dysku oraz symulacja bez Unity. **Nikt z działu nie uruchomił gry.** Liczby strojenia to WORKING_VALUE.

## Diagnoza
| Co widać | Dowód | Skutek |
|---|---|---|
| Na żadnym kadrze nie jedzie inny pojazd | `hud.jpg`, `kurs.jpg` | Droga jest dekoracją. |
| Dwujezdniowa DW678 przez kilka kilometrów jest pusta w obie strony. Na ortofotomapie tego samego odcinka widać kilkadziesiąt aut. | `kurs.jpg`, orto dw678-03 i dw678-01 | Najbardziej ruchliwe miejsce trasy wygląda na zamknięte. |
| Pobocze to jeden kolor trawy aż do krawężnika | `hud.jpg` | Brak poczucia prędkości i skali. |
| Brak znaków szczególnych. Horyzont to jasne bloki bez szczegółów. | `kurs.jpg` | Nie da się powiedzieć „skręcam za tym przystankiem”. |
| Słońce i chmury różnią się głównie niebem | `kurs.jpg` | Drugi przejazd wygląda jak pierwszy. |

## 10 pomysłów
Skala 1–5. Praca i ryzyko: mniej znaczy lepiej. To ocena działu, nie pomiar.

| # | Pomysł | Radość | Praca | Ryzyko |
|---|---|---|---|---|
| **1** | Auta na prostych odcinkach DW678 (zbudowane, do sprawdzenia w grze) | 5 | 3 | 3 |
| **2** | Trzy prawdziwe punkty orientacyjne ze wskazówką dyspozytora: wiadukt nad drogą 3,2 km przed celem, ekrany, przystanek | 4 | 3 | 1 |
| **3** | Jeden czytelny zakład: numery ramp, ślady opon, odstawiona naczepa | 4 | 3 | 2 |
| 4 | Pobocze: pas kruszywa, nierówna krawędź trawy, kępy | 4 | 3 | 2 |
| 5 | Auta przejeżdżają ronda i ustępują | 4 | 5 | 4 |
| 6 | Szum mijanego auta i podmuch przy ciężarówce z naprzeciwka | 4 | 2 | 1 |
| 7 | Światła aut o zmierzchu i w deszczu | 4 | 3 | 3 |
| 8 | Inne ciężarówki i autobus w ruchu | 3 | 3 | 3 |
| 9 | Natężenie ruchu zależne od godziny | 3 | 1 | 1 |
| 10 | Po dostawie palety zostają przy rampie na następny raz | 3 | 2 | 1 |

**Wybrane:** 1, 2 i 3. Po odbiorze nr 1 najtańszym wzmocnieniem jest nr 6.

## Zbudowane: ruch na prostych odcinkach
- **Gdzie:** ostatnie 5,8 km `etap2-powrot` i ten sam odcinek w `etap2-tam`. To o 0,8 km więcej, niż zakładał plan, bo proponowane miejsce startu leży 5,73 km przed celem.
- **Jak dzielimy drogę:** gra sama planuje trasę na swoim grafie i wycina odcinki między skrzyżowaniami. Wyszło 3 w stronę celu (2,7 km) i 5 w przeciwną (3,9 km). Najdłuższy ma 1,7 km. Na rondach i skrzyżowaniach auta nie jeżdżą.
- **Dwie osobne jezdnie:** auta z naprzeciwka jadą za pasem zieleni, więc zderzenie czołowe wymaga wjazdu gracza pod prąd.
- **Pojawianie się:** co najmniej 350 m od zestawu albo 150 m za nim, poza kamerą. Najwyżej 8 aut naraz.
- **W tę samą stronę:** większość aut pojawia się daleko przed graczem i odjeżdża, więc jest **mało widoczna**. Wyprzedzanie zdarza się rzadko, głównie gdy zestaw jedzie wolno. Częstsze wymaga przejazdu przez ronda (pomysł 5).
- **Po zderzeniu** auto staje się zwykłym ciałem fizycznym i jest usuwane, gdy gracz odjedzie, najpóźniej po 90 s.
- **Modele:** własne auta zaparkowane z kafli (`world-street-props` w `docs/LICENSES.md`), bez nowych zasobów. Koła się nie kręcą, światła nie świecą.
- **Wyłącznik:** Ustawienia → Rozgrywka → „Inne samochody”. Uruchomienie: `-traffic 0` wyłącza, `-traffic 1` włącza, `-traffic 2..32` ustawia limit aut, `-traffic_log 1` wypisuje stan co 5 s.
- **Strojenie:** `Gameplay/Resources/Nav/road_traffic.authored.json`.

### Wyniki symulacji (`tools/traffic-runner`, 12 z 12 testów)
| Miara | Wynik |
|---|---|
| 20 przejazdów, 50–82 km/h | 15–18 aut z naprzeciwka w każdym (cel: co najmniej 5) |
| Stłuczki | 0 w 20 zwykłych i 0 w 20 z nagłym hamowaniem i zmianami pasa |
| Pamięć w pętli symulacji | 0 bajtów na 6000 kroków. Część w Unity do zmierzenia. |
| Zniknięcie auta na oczach gracza | 0 w zwykłych przejazdach, 2 na ok. 540 minięć przy nerwowym kierowcy |
| Zestaw w poprzek drogi przez 10 minut, jazda pod prąd | bez kontaktu, nikt nie blokuje drogi na stałe |

Zestaw w symulacji to uproszczony model na torze, bez prawdziwej fizyki. Kierowca „nerwowy” patrzy w lusterko przed zmianą pasa. Zajechanie drogi bez patrzenia nie było sprawdzane.

## Miejsce startu pierwszego kursu (UNVERIFIED do sprawdzenia w grze)
**Dodatkowy prawy pas DW678 w kierunku Białegostoku, kafel `dw678-03`, 5,73 km przed celem.**

| Pole | Wartość |
|---|---|
| Punkt ciągnika (`startX`, `startY`, EPSG:2180) | 773333.1, 586126.1 |
| Kierunek (`startYawDeg`) | 41,3° (północny wschód) |
| Zajęte miejsce | od (773325.7, 586117.6) do (773336.5, 586130.0), 16,5 m |
| Asfalt w siatce gry | 11 m, trzy pasy po ok. 3,5 m. Zestaw stoi na skrajnym prawym, zapas do krawędzi ok. 0,7–1 m. |
| Przed zestawem | ok. 40 m tego pasa, potem 590 m prostej do pierwszego ronda. Dwa zwykłe pasy obok są wolne. |

**Dlaczego wiarygodnie:** to pas zjazdowy do firm przy ul. Mazowieckiej (na ortofotomapie warsztaty i place z pojazdami). Zmiennik mógł tam zjechać i oddać zestaw. Najbliższy przystanek po tej stronie jest ok. 190 m dalej.

**Słabe strony:** postój na pasie zjazdowym jest naciągany prawnie, więc opis powinien mówić o krótkiej zamianie, z włączonymi światłami awaryjnymi. Kurs ma 5,7 km zamiast 4–5. Szacunkowo jazda trwa ok. 7 minut bez cofania.

**Zapas:** żwirowy plac przy rondzie, okolica (774245, 586895), ok. 4,5 km przed celem. Miejsca jest dość i postój jest naturalny, ale od razu wjeżdża się na rondo, a nawierzchni w grze nie sprawdzono. **Odrzucone:** zatoka 4,85 km przed celem, bo to przystanek Księżyno/Borsucza.

Kariera potrzebuje osobnego wpisu kursu z punktem odbioru w tym miejscu i trasą od `dw678-03`.

## Co obejrzeć i zmierzyć w grze
1. Start `etap2-powrot` z `-traffic_log 1`. W logu ma być `[TRAFFIC] ready: 8 sections`, potem `models` powyżej 0, `no_road` blisko 0 i `contacts=0`.
2. Czy auta stoją na asfalcie: nie wiszą, nie toną, nie jeżdżą po wiadukcie nad drogą (3,2 km przed celem).
3. Czy jadą przodem do przodu, środkiem swojego pasa, i czy lakier oraz szyby wyglądają jak na autach zaparkowanych.
4. Czy widać moment pojawienia się auta na długiej prostej.
5. Szwy kafli `dw678-03/02/01`: brak skoku auta przy przesunięciu początku układu.
6. Celowe uderzenie w auto: czy reaguje naturalnie i czy zestaw nie wystrzeliwuje.
7. Klatki i GC z ruchem i bez (`-traffic 1` i `-traffic 0`) na tym samym odcinku. Cel: 60 klatek na GTX 1070.
8. Wyłącznik w ustawieniach w trakcie jazdy i zapis po restarcie.
9. Miejsce startu: czy zestaw mieści się na pasie i czy nic nie stoi w obrysie.
10. Testy EditMode `RoadTrafficTests`.

## Uwagi Astry
Źródło: `artifacts/studio/astra/swiat.md`. Astra widziała tylko obrazy.

| Uwaga | Decyzja | Powód |
|---|---|---|
| Martwe drogi | przyjęta | Potwierdzają zrzuty. Zbudowane na prostych. |
| Wyjazd z podporządkowanej w pierwszej próbie | odłożona | Reżyser: skrzyżowania dopiero później. |
| Podlasie bez tożsamości, 500 m ze zdjęć | przyjęta na później | Pomysł 2, zadanie 11 w planie. |
| Pobocza jak makieta | przyjęta na później | Widać na `hud.jpg`. Pomysł 4. |
| Światło słabo modeluje przestrzeń | odłożona | Zadanie 15, wymaga renderów w Unity. |
| Plac nie mówi, gdzie pracować | przyjęta na później | Pomysł 3. |
| Powrót po własnych śladach | przyjęta na później | Pomysł 10. |
| Rytm drogi | przyjęta | Połączona z pomysłem 2. |
| Zmiana w zakładzie o różnych porach | odłożona | Najpierw jeden czytelny zakład. |
| Wyciąć „Klakson” z ekranu | przyjęta | Robi to dział interfejs. |
| Najpierw jeden korytarz, potem miasto | przyjęta | Zgodne z planem reżysera. |
| Trzy dni na kilometr DW678 | kierunek przyjęty, termin odrzucony | Astra nie widziała kodu. |
