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

## Fala 5 — PLAN 11, 26.12.2026

### Trzy punkty na powrocie

Pomiar na połączonej trasie GPS dla zestawu 38,5 t, w kierunku Białegostoku. Kilometry do celu nawigacji, współrzędne w EPSG:2180. Wszystkie trzy miejsca leżą na kaflu `dw678-01`. Wykorzystujemy obiekty tego kafla. Bez przebudowy świata.

| Do celu | Miejsce i dowód w danych OSM | Wskazówka dyspozytora | Najwcześniej |
|---|---|---|---|
| 3,19 km | Wiadukt w220392586 (`bridge=yes`, warstwa 1) przecina łuk DW678 w626904183 nad jezdnią w punkcie 775239,53 / 587645,24. | Łuk pod wiaduktem. | 155 m przed |
| 3,00 km | Ekrany w778008190 i w778008191 przy w626904183, dalej w779421837. Początek w778008190 przy 775290,98 / 587819,81, ok. 18 m w lewo od osi naszej jezdni. Wjazd na rondo przy 2,68 km do celu. | Za ekranami rondo. | 115 m przed |
| 2,02 km | Kleosin/Pętla, n5948178808, nr 743, przy w665616300. Słupek przy 775612,85 / 588708,99, ok. 6,5 m na prawo od osi jezdni. | Przystanek po prawej. | 135 m przed |

- Źródła w `Data/Regions/dw678-01/` obejmują `roads.graph.json` (przebieg jezdni i wiaduktu), `generated/streetscape_sources.json` (ściany i przystanek), `generated/osm_context.json` (przystanek) i `overrides.yaml` (ekrany). W `generated/streetscape_qa.json` dla tych dwóch ekranów przypisano 40 m przeszklonych paneli, a w całym kaflu policzono 9 słupków przystankowych. Widok każdego z kabiny **UNVERIFIED**.
- Tylko przyjęty `etap2-powrot`, jazda do celu po trasie, włączone podpowiedzi i widoczna minimapa. Tekst zastępuje odległy manewr na maksymalnie 4 s. Na ten czas znika też wskazówka na ekranie w kabinie. Manewr w odległości do 310 m, zapowiedź głosowa GPS, ostrzeżenie o ograniczeniu, pierwsza godzina i otwarte menu mają pierwszeństwo. Jeśli okno minie, wiadomość przepada.
- Po pokazaniu wiadomości zapisujemy jej bit przy najbliższym zwykłym zapisie kursu. Starsze zapisy bez pola `landmarksSeen` zaczynają z zerem. Nowe zlecenie ma własny komplet. Bez nagrań dyspozytora.

### Auta na trasie

- Światła pozycyjne i mijania działają poniżej 6° wysokości słońca, przy aktywnym opadzie lub mokrej nawierzchni od 0,25. Mokra droga jest też sygnałem dla ustawień pogody bez osobnej symulacji opadu. Stop działa niezależnie od pory dnia przy opóźnieniu powyżej 0,45 m/s² oraz po zatrzymaniu. Progi i jasność są WORKING_VALUE.
- Świecą powierzchnie lamp obecnych aut. Dwa najbliższe w promieniu 75 m dodatkowo oświetlają drogę. Jeden wspólny snop na auto, bez cieni, do 45 m. Bez zmian aut zaparkowanych. Sprawdzono oznaczenia materiałów w `art-source/world/props/props_meta.json` oraz geometrię i UV w lokalnym obiekcie LFS `street_props.glb` dla 24 aut × 3 poziomy szczegółowości.
- **Koła pozostają nieruchome.** W `tools/worldgen/streetscape/life_cars.py` powstają w tej samej siatce co nadwozie. W 72 węzłach GLB brak obiektów potomnych, a `InstanceImporter` składa po jednej siatce na poziom. Osobne osie obrotu wymagają zmiany modeli.
- Szum z istniejącej pętli opon `roadRollLoop` (zapasowo `windLoop`) do 60 m. Zmienia wysokość przy mijaniu i cichnie w kabinie, z suwakiem otoczenia oraz podczas zapowiedzi GPS. Gdy brakuje obu nagrań, auto milczy.

### Kontrola offline i odbiór w grze

C# 9, Roslyn i biblioteki Unity 6000.3.28f1, 12 modułów bez błędów. W sprawdzeniu `Game.Gameplay` dodano odwołanie kompilatora do UnityEngine.UI wymagane przez istniejący `MapOffers.cs`. Pliki asmdef bez zmian. DXC z nagłówkami URP skompilował oba etapy lamp i próbę funkcji oświetlenia świata.

`dotnet test -c Release` przeszedł dla traffic-runner 27/27, first-course-runner 29/29, loop-runner 99/99 i nav-runner 279/279. Test WAV początkowo odrzucił wskaźnik LFS. Powtórzenie z 100 nagraniami z lokalnego magazynu LFS w katalogu testowym przeszło. Próby na ścisłej trasie przy 12, 19 i 25 m/s uwzględniają wyzwalanie zapowiedzi GPS z założonym czasem 5 s. Pomiary 6000 kroków logiki wskazówek, świateł i szumu dały 0 B.

**UNVERIFIED — producent sprawdza w Unity.** Nie uruchamiano Unity ani `build_world`.

1. Przejechać od 3,4 do 1,9 km przed celem. Zobaczyć łuk i wiadukt, ekrany przed rondem, słupek po prawej. Sprawdzić czytelność, czas, brak drugiej strzałki w kabinie i brak nakładania się z nauką lub głosem GPS. Powtórzyć po wczytaniu i po zawróceniu.
2. Porównać dzień, zmierzch i opad. Sprawdzić światła z obu kierunków, stop przy zwalnianiu za zestawem, zmianę szczegółowości przy 28 i 110 m oraz brak białych świateł z tyłu.
3. Posłuchać mijania w kabinie i z zewnątrz, także przy zmianie kafla, wyciszeniu otoczenia i wyłączeniu ruchu. Sprawdzić, czy po stłuczce nie zostaje szum.
4. Porównać czas klatki GPU i GC w pętli jazdy przy `-traffic 0` i `-traffic 1` bez logowania. Sprawdzić wznowienie prawdziwego starszego zapisu.

## Runda 4 · Dyspozytor na DW678

Poniższe teksty i kolejność zastępują wcześniejszy opis wskazówek. Planer potwierdził wspólną końcówkę z Mazowieckiej, z zakładu i z ładunkiem stałego klienta.

| Miejsce | Wskazówka | Co potwierdza trasa |
|---|---|---|
| Wiadukt | Zwolnij przed łukiem pod wiaduktem. | Około 3187 m do celu. Jezdnia wygina się w lewo pod przeprawą. |
| Ekrany | Za ekranami wybierz 2. zjazd z ronda. | Początek ekranów 3003 m przed celem, wjazd na rondo 2679 m. Inny zjazd lub inna odległość do ronda wycisza poradę. |
| Kleosin/Pętla | Za przystankiem jedź 1 km prosto. | Od przystanku do lekkiego skrętu w prawo jest około 1065 m. Wcześniejszy manewr w ciągu kilometra wycisza poradę. |

W próbach z głosem GPS symulowanym przez 5 s każda wskazówka pojawiła się raz. Na pierwszym kursie i zwykłym powrocie sprawdzono 12, 19 i 25 m/s, na stałym powrocie 19 m/s. GPS i cofanie mają pierwszeństwo przed dyspozytorem, a dyspozytor przed nauką. Okno przy ekranach zaczyna się do 165 m przed nimi, żeby zostawić czas na przygotowanie do ronda. To wartość robocza.

**UNVERIFIED** · W kabinie od 3,4 do 1,9 km przed celem sprawdzić czas na przeczytanie obu wierszy, zgodność z widokiem, numer zjazdu oraz ciszę po zmianie trasy. Powtórzyć po wczytaniu. [Pełna lista odbioru rundy 4](merge.md).
