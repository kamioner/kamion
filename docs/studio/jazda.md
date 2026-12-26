# Dział: jazda

Podstawa: zrzuty `menu.jpg`, `card.jpg`, `hud.jpg`, `kurs.jpg` (25.12.2026, build #13), kod, decyzje D84, D90, D92, D94 i uwagi Astry. Dział nie uruchamiał gry i nie słyszał dźwięku. Wszystko o odczuciu jazdy, brzmieniu i wyglądzie nowych elementów jest **UNVERIFIED**.

## Diagnoza

| Obszar | Co wiemy | Wniosek |
|---|---|---|
| Prowadzenie | Właściciel ocenił jazdę na placu 5/5 (D84), na klawiaturze. Pad i kierownica nieocenione. | Nie ruszać fizyki. Zadanie to pokazać graczowi to, co ona już liczy. |
| Kamery | Kabina 70° (D90), duże lusterka z osobną regulacją dla cofania. | Dobra baza. W lusterku widać długi bok naczepy, a nie miejsce, w które ma wjechać, bo na asfalcie nic nie było. |
| Cofanie | Gracz czytał „godz. 12 · 8 m · Ustaw ciągnik na linii przodem do flagi”. Kamera cofania pokazywała obraz bez żadnej podpowiedzi. | **Najsłabsze miejsce.** Najtrudniejszy manewr w grze był jedynym bez pomocy wzrokowej i bez drogi wyjścia. |
| Cofanie, błąd | Pasek z tekstem stoi na wysokości ok. 21% ekranu, a obraz kamery cofania zajmuje górne ok. 30%. Z kodu wynika, że napis zasłaniał obraz (zrzutu z biegiem R nie mamy). | Naprawione: napis schodzi pod kamerę. |
| Dźwięk | Silnik, opony, powietrze, brzęczyk cofania, stuk zawieszenia i sprzęgu są w grze. Trafienie w rampę nie miało własnego dźwięku. | Dodane z istniejącego nagrania. |

## 10 pomysłów
Skala 1–5. Radość: więcej = lepiej. Praca i ryzyko: mniej = lepiej. Ocena działu, nie pomiar.

| # | Pomysł | Radość | Praca | Ryzyko | Wybór |
|---|---|---|---|---|---|
| 1 | Pole dla naczepy na asfalcie, przewidywany tor i trzy liczby przy kamerze cofania | 5 | 3 | 2 | **tak** |
| 2 | „Spróbuj od nowa” i „Oddaj placowemu” | 5 | 3 | 3 | **tak** |
| 3 | Chwila trafienia: pole zielenieje, stuk, wynik w centymetrach | 4 | 1 | 1 | **tak** |
| 4 | Ślad kół naczepy z góry po udanym cofaniu (plan, nr 12) | 5 | 3 | 2 | następny |
| 5 | Kamera przez 3–4 s pokazuje zestaw przy rampie | 4 | 2 | 2 | z finałem (plan, nr 8) |
| 6 | Studzienka stuka kolejno pod osiami ciągnika i naczepy | 4 | 3 | 3 | później |
| 7 | Przytrzymanie klawisza przybliża koła naczepy w lusterku | 4 | 2 | 2 | później |
| 8 | Odbicie dźwięku od ściany narasta przy rampie | 3 | 3 | 3 | później |
| 9 | Ten sam wyjazd pusty i z 24 t, bez podpowiedzi o masie | 4 | 2 | 1 | później, z karierą |
| 10 | Obraz kamery cofania odwrócony jak w lusterku | 3 | 1 | 3 | zatwierdzone 26.12, w toku |

Nr 10: dziś lewa strona obrazu to prawa strona naczepy. Zmiana jest mała, ale rusza coś, co właściciel ocenił na 5, więc zostaje bez zmian. Strzałka „← 0,9 m” jest zgodna z tym, co widać na obrazie.

## Co zbudowano: cofanie, którego można się nauczyć

**Na asfalcie** (widać w lusterkach i w każdej kamerze)
- Żółte pole 4 × 17 m, dokładnie to, które sprawdza bramka rozładunku. Otwarte od strony placu, z grubą linią przy rampie i osią wychodzącą 12 m na plac.
- Osobne pole startu cofania dla ciągnika, ze strzałką. Znika, gdy gracz się ustawi.
- Pole zielenieje, gdy cała naczepa stoi w środku.

**Kamera cofania** (bieg R)
- Dwie linie pokazują, którędy pójdzie naczepa przy obecnym skręcie, na 12 m, z poprzeczkami po 2, 5 i 10 m. Są białe. **Zielone znaczy: z tym skrętem naczepa zmieści się w polu.**
- Pod obrazem: „Jeszcze 9,3 m”, „Od osi ← 0,9 m”, „Kąt 8°”.

**Wyjście z kłopotów**
- Gra zapamiętuje miejsce i ustawienie zestawu tuż przed cofaniem. Gdy gracz go nie zapisał (np. wczytana gra), używa zmierzonego startu z danych kursu.
- Przytrzymanie klawisza luzu (domyślnie 2, na padzie B) przez 0,7 s albo kliknięcie paska otwiera wybór. Gra stoi w pauzie, działa mysz, klawiatura i pad.
- „Spróbuj od nowa”: zestaw wraca do tego miejsca, kurs i ładunek zostają.
- „Oddaj placowemu”: po dwóch nieudanych próbach. Placowy ustawia naczepę, rozładunek potwierdza gracz. Opis: „Dostawa się liczy, manewr nie dostaje oceny”.
- Pasek z podpowiedzią pokazuje się dopiero, gdy gracz stoi 4 s w połowie manewru albo ma już nieudaną próbę.

**Trafienie:** ciężki stuk (istniejące nagranie zawieszenia), błysk zielonego pola i wynik: „Idealnie za pierwszym razem. 12 cm od osi, kąt 1°.” „Idealnie” = do 30 cm i 3°.

**Ustawienia → Lusterka → Cofanie do rampy:** wyłączona / samo pole / pełna (domyślnie). Powrót przytrzymaniem luzu działa przy każdym ustawieniu.

Progi 0,7 s, 4 s, 2 m, 12 m, 30 cm i 3° to `WORKING_VALUE`.

### Uczciwie o pieniądzach
Gra nie ma dziś żadnej premii za manewr, więc placowy niczego nie odejmuje i ekran tego nie obiecuje. Jeśli `kariera` doda premię, dane są gotowe: `DockManoeuvre.Last` (`OffsetM`, `AngleDeg`, `Tries`, `Perfect`, `HandedOver`). Nie są zapisywane na dysku.

### Pliki
Czyste klasy: `ReversePath` (tor), `DockReading` (odczyt), `DockTries` (próby i punkt powrotu). Warstwa Unity: `DockManoeuvre`, `DockPaint`, `DockHelpView`, `DockChoicePanel`, `DockAssist`, shader `DockGuide`. Małe zmiany: `DeliveryDockAdapter` (3 nowe metody), `NavText`, `AudioCues`, `TruckAudioController`, `DrivingHud`, `DrivingLabBootstrap` (Esc zamyka wybór), ustawienia. Wszystko własne, bez nowych zasobów do `LICENSES.md`.

## Sprawdzone bez Unity
- `dotnet test tools/dock-runner/Tests/DockTests.csproj -c Release`: 35/35. Prosta, znane okręgi (15, 12,5 i 40 m, przód i tył), wzór na tractrix, jazda tam i z powrotem, zgodność zielonego pola z bramką w 20 000 losowych ustawień, brak alokacji.
- `tools/physics-runner`: 476/476, w tym złote przebiegi. Kod fizyki nie ma żadnej zmiany względem main. Pierwszy przebieg miał 1 błąd w złotej telemetrii, drugi na tych samych plikach był czysty. Test pisze do wspólnego pliku w katalogu tymczasowym, więc najpewniej wszedł w drogę przebieg innego działu. To przypuszczenie.
- `hud-runner` 31/31, `controls-runner` 35/35, `loop-runner` 75/75, `settings-runner` 3/3.
- Cały kod gry kompiluje się kompilatorem Unity 6000.3.28f1, także po próbnym złączeniu z `studio-pierwsza-godzina`. Złączenie z nią i z `codex-integ-gra-s25` nie daje konfliktów w git.
- Układ linii obejrzany na szkicu policzonym z geometrii kamery. Po nim zmieniono kolor toru z żółtego na biały, bo zlewał się z polem.

## Co obejrzeć w grze (wszystko UNVERIFIED)
1. **Najpierw:** testy Unity, w tym nowy `DockHelpTests` (PlayMode). Czy shader `Kamion/Dock Guide` działa w buildzie i nie jest różowy.
2. `etap2-powrot`, dojazd na plac: żółte pole i pole startu leżą na asfalcie, nie migoczą, nie wiszą. Pełne słońce, pochmurno, zmierzch i noc.
3. Czy pole widać w obu lusterkach z fotela i czy nie wygląda jak naklejka.
4. Bieg R: linie zgadzają się z tym, gdzie naczepa naprawdę jedzie. Prosto, ze skrętem i ze złamanym zestawem.
5. Napis „Rampa · Cofnij do rampy” stoi pod kamerą i odczytami. 1280×720, 1920×1080 i 21:9.
6. Cofnij 5 m krzywo, stań na 4 s, przytrzymaj 2. „Spróbuj od nowa”: zestaw stoi jak przed cofaniem, nie podskakuje, ładunek i kurs bez zmian, da się dokończyć i dostać wypłatę.
7. To samo dwa razy, potem „Oddaj placowemu”: naczepa w polu, pojawia się „Potwierdź rozładunek”, wypłata przechodzi. Szczególnie na `magazyn-wiadukt`: czy ciągnik przed polem nie stoi w płocie. Gdy coś przeszkadza, gra ma powiedzieć „Miejsce jest zajęte”.
8. Wybór obsłużony samym padem i samą klawiaturą. Esc wraca do jazdy, a nie do menu.
9. Stuk przy rampie: czy jest słyszalny i czy pasuje.
10. Wczytanie gry w połowie manewru i powrót do startu z danych kursu.
11. Profiler: zero alokacji podczas cofania, koszt pola i linii na wszystkich poziomach grafiki.

## Po scaleniu z innymi działami
`pierwsza-godzina` ma własny licznik prób `DockAttempts` i puste gniazda `PlaceAtReverseStart` / `PlaceInDock`. Oba rozwiązania działają obok siebie: ich przyciski pozostają nieaktywne, dopóki gniazda są puste. **Nie podpinać obu naraz**, bo gracz dostanie dwa liczniki. Do ustalenia przez producenta, propozycja: zostaje `DockTries` razem z panelem, a kod czytający `Attempts.HandedOver` przechodzi na `DockManoeuvre.Last`. Ich podpowiedzi krok po kroku zostają bez zmian. Teksty tego działu są w jednym miejscu: `DockTexts`.

## Uwagi Astry
Astra widziała zrzuty i starszą wersję kodu.

| Uwaga | Decyzja | Powód |
|---|---|---|
| Lusterka słabo pokazują geometrię, przybliżanie na przytrzymanie | przyjęta częściowo | Regulacja kąta dla cofania już jest. Brakowało punktu odniesienia na asfalcie i to dodano. Przybliżanie: pomysł 7. |
| GPS konkuruje z manewrem, zwinąć go na placu | przyjęta, oddana `interfejs` | Zadanie 6 z planu. Tutaj usunięto zegar i metry z paska oraz przesunięto go z obrazu. |
| Martwe zegary i czarny ekran w kabinie | odłożona | Na `hud.jpg` zegary działają, ale są ciemne, a telefon obok kierownicy jest czarny. To praca przy materiałach. |
| Skokowy obraz w lusterkach, 15 Hz przy 30 kl./s | potwierdzona w kodzie, bez zmiany | Na High główne lusterko odświeża się co drugą klatkę (30 Hz przy 60 kl./s). Zmiana kosztuje wydajność, najpierw pomiar. |
| Losowość rozmywa dźwięk naczepy | częściowo nieaktualna | Zmianę kierunku siły na siodle kod rozpoznaje wprost. Reszta wymaga odsłuchu. |
| Ta sama dziura pod kolejnymi osiami | przyjęta na później | Pomysł 6. |
| Ostatnie pół metra na słuch | przyjęta na później | Pomysł 8. |
| Egzamin z pamięci mięśniowej, pusto i 24 t | przyjęta na później | Pomysł 9. |
| Wyciąć „Klakson” z ekranu | przyjęta, oddana `interfejs` | Zadanie 6 z planu. |
| Walidacja przez odczucie kierowcy, próba z pięcioma osobami | przyjęta | Pasuje do zadania 9. Progi 3° i 30 cm użyto w ocenie „Idealnie”. |
| Najpierw dwa dni tylko na cofanie pod jedną rampę | przyjęta | To jest ta praca. |

## Fala 5 — finał cofania (PLAN 8 i 12)

Po potwierdzeniu rozładunku gra księguje wypłatę, wywołuje zapis kursu i rozlicza paliwo przed pierwszym ujęciem. Kamera pokazuje zestaw przy rampie przez 3,5 s, a potem plac z góry przez 5 s. Kolejne naciśnięcie klawisza, przycisku pada lub myszy od razu prowadzi do istniejącej karty wypłaty. W tej samej klatce nie można jeszcze odpowiedzieć na ofertę. Po wczytaniu zakończonego kursu od razu widać kartę.

### Co pokazuje ślad

- Dwie białe linie prowadzą po punktach styku lewego i prawego koła ostatniej osi naczepy. Zielony obrys pokazuje stanowisko. Z propozycji Astry wybrałem ślad samej naczepy na rzeczywistym widoku placu, żeby obie linie można było odczytać bez dodatkowej legendy dla ciągnika.
- Żółty romb wskazuje najmniejszą zmierzoną odległość w bok od środka śladu koła do przeszkody. Pomiar sięga 4 m na wysokości 0,5 m i pomija własny zestaw. Obejmuje tylko obiekty z kolizją przy tylnej osi. Jeśli niczego nie wykryto, gra opisuje odstęp do bocznej linii stanowiska, gdy oba koła były w polu.
- Niebieskie kółka wskazują początek podjazdów do przodu po cofaniu. Próg w obu kierunkach wynosi 37,5 cm. Krótkie drgania na postoju nie powinny dawać poprawek.
- Bufor ma 402 miejsca. Rejestrator pobiera próbki po kroku fizyki co najmniej co 12,5 cm, przycina początek do ostatnich 50 m i dopisuje końcówkę po rozładunku. Współrzędne są względem mapy. Nowa próba, przestawienie przez placowego i wczytanie gry rozpoczynają nowy ślad. Przy mniej niż 0,5 m danych gra pomija widok z góry. Format zapisu bez zmian. Czasy i progi to `WORKING_VALUE`.

### Sprawdzone poza Unity

Kompilator C# z bibliotekami Unity 6000.3.28f1 przyjął kod gry i zestaw PlayMode. `dotnet test` w Release dał 269/269. Z tego `dock-runner` 47, `loop-runner` 98, `controls-runner` 35, `hud-runner` 60 i `first-course-runner` 29. Test 100 tys. odczytów bufora wykazał 0 B alokacji. Próby zapisu obejmują starsze wersje księgi i wznowienie po wypłacie sprzed zapisu stanu kursu. Raporty TRX są w `artifacts/studio/fala5/jazda/tests`.

### Do obejrzenia w grze — UNVERIFIED

1. Uruchomić `Wave16RampSettlementTests` w PlayMode. Nowe próby sprawdzają odczyt kół, płot, alokacje rejestratora, kadr, powrót kamery i ponowny odczyt wypłaty.
2. Na obu rampach cofnąć po łuku z dwoma podjazdami. Sprawdzić widoczność zestawu mimo hali i ogrodzenia, położenie śladów, rombu i kółek przy 1280×720 i 21:9, w słońcu i po zmroku. Powtórzyć po „Spróbuj od nowa” i po oddaniu placowemu.
3. Obejrzeć całość, potem pominąć każde ujęcie osobno przez Enter, Esc, przyciski pada, Start i spust. Sprawdzić też drugi klawisz przy trzymanym pierwszym. Nie powinno się otworzyć menu ani przyjąć kolejnego kursu. Po zamknięciu karty sprawdzić kabinę, kamerę za zestawem, obrót, lusterka, HUD i dalszą jazdę.
4. Zamknąć grę podczas każdego ujęcia. Po wznowieniu sprawdzić jeden wpis wypłaty, saldo z paliwem, pustą naczepę i możliwość przyjęcia następnego kursu. Wczytać też starszy zapis w połowie cofania.
5. W Profilerze sprawdzić alokacje i koszt pomiaru na placu. Unity i generatora świata nie uruchamiano.

## Fala 7 — instruktor cofania i ekran na wstecznym

Na wstecznym pod kamerą pojawia się jedno polecenie. „Skręć w prawo” oznacza kierunek kierownicy. „Tył w polu, cofaj prosto” dotyczy tylnej części naczepy. Kiedy w polu mieszczą się wszystkie narożniki, głos przejmuje dotychczasowy komunikat o zatrzymaniu, postojowym i rozładunku. Podjazd do przodu dowolnej długości jest korektą. Licznik rośnie tylko po skutecznym „Spróbuj od nowa” po co najmniej 2 m cofania.

- Instruktor czyta położenie obu członów, kąt kół i prędkość. Model toru z kamery przewiduje położenie środkowej osi naczepy po odkręceniu kierownicy. Na prostym dojeździe celem jest oś pola. Pod Wiaduktem tor omija zabudowę według własnego przejazdu próbnego z S25, próbkowanego co 2 m względem stanowiska. Ten sam tor obowiązuje na skróconym kursie do tej rampy.
- Zmiana kierunku ma dwa progi i co najmniej 0,65 s na przeczytanie. Utrata wiarygodnego toru, przekroczenie 9 km/h, zbyt duże złamanie zestawu i trafienie w pole przerywają zwykłą wskazówkę od razu. Po utracie toru skręt wraca po 0,3 s stabilnych danych. Przy złamaniu od 54° instruktor proponuje podjazd, a po rozprostowaniu sprawdza tor przed powrotem do R. Progi to WORKING_VALUE.
- Na monitorze obraz w R zajmuje 30–32% szerokości ekranu, także na monitorach panoramicznych. Znikają minimapa i zegary kursu. Po wyłączeniu R wracają, również przy kamerze włączonej na stałe. Obie pary lusterek mają własne miejsce. Ustawienia → Lusterka → Pomoc przy cofaniu → „+ liczby” włącza odległość, odchylenie i kąt. Dotychczasowe wartości 0, 1, 2 zachowane. Dawna pełna pomoc to teraz „instruktor”. Bez zmian w fizyce i formacie zapisu.

### Próba kierowcy wykonującego wyłącznie polecenia

`dotnet test tools/dock-runner/Tests -c Release`, test `ReverseCoachTests.FollowOnlyCues`. Starty ciągnika z katalogu obu kursów. W każdej serii 5 przesunięć w bok × 5 kierunków ciągnika × 3 kąty złamania × 2 prędkości. Wartości rozłożone równomiernie od minus do plus podanej granicy. Seria szersza ponownie obejmuje pozycję centralną.

| Seria | Wiadukt, etap2-powrot | Prosty dojazd, etap2-tam | Razem |
|---|---:|---:|---:|
| Do 1 m, 5° ciągnika, 5° złamania | 150/150 | 150/150 | 300/300 (100%) |
| Do 3 m, 15° ciągnika, 10° złamania | 105/150 | 91/150 | 196/300 (65,3%) |
| Łącznie | 255/300 | 241/300 | **496/600 (82,7%)** |

Kierowca reaguje po 0,3 s. Trzyma wskazany skręt do 40° albo prostuje koła z szybkością 30°/s. Jedzie 0,8 lub 1,2 m/s, krok 0,05 s, limit 180 s. „Podjedź” oznacza jazdę do przodu z prostowaniem kół. Po „Stop” z opóźnieniem reakcji wszystkie narożniki muszą przejść rzeczywisty warunek rozładunku `DockEnvelope.Fits` z zerową tolerancją. Każda cisza kończy przejazd bez zaliczenia. Tak zakończyły się 102 próby w szerszej serii, a 2 inne nie dały trafienia. W 37 przejazdach kierowca podjeżdżał do przodu.

To symulacja kinematyczna `ReversePath` dla ciągnika 4×2 z naczepą 13,6 m. Pomija poślizg, kolizje, czas przełączenia biegu i drogę hamowania po reakcji. Na rzeczywistym placu trzeba sprawdzić odstęp od ścian i ogrodzenia. Instruktor nie wykrywa przeszkód.

### Sprawdzone poza Unity

- Kompilator C# z bibliotekami Unity 6000.3.28f1 przyjął kod gry i PlayMode. Test pętli instruktora po rozgrzaniu wykazał 0 B przy 10 000 odczytów.
- Testy Release przeszły w zestawach dock 56, HUD 67, pierwszego kursu 41, pętli gry 160, sterowania 36 i ustawień 3. Obejmują stare księgi i zapisy bez paliwa. W nawigacji 280/281 w kopii ze wskaźnikami LFS. Test podpisów WAV przeszedł osobno z tej samej biblioteki testowej na lokalnych nagraniach projektu z identycznym manifestem. Raporty TRX są w `artifacts/studio/fala7/jazda/tests`, wyniki przejazdów w `drive.log`.
- Test układu objął m.in. 1280×720, 1920×1080, 21:9 i 32:9, trzy skale HUD oraz skrajne ustawienia położenia lusterek. Kamera zachowuje proporcje 16:9.

### Co obejrzeć w grze — UNVERIFIED

1. Na „Przejmij zestaw” od wyznaczonego startu cofać powoli według napisów. Obejrzeć łuki przy bramie i budynku, zgodność kierunku kierownicy z napisem, brak drugiej instrukcji z rampy i przejście do zatrzymania. Powtórzyć na prostym dojeździe.
2. Złamać zestaw, podjechać ponad 12 m, wrócić na R. Sprawdzić tę samą próbę, potem dwa świadome powroty do startu i dostępność placowego. Wczytać stary zapis w trakcie manewru.
3. Na 720p, 1080p i ekranie panoramicznym sprawdzić czytelność najdłuższej wskazówki, wszystkie cztery szkła, tryb „+ liczby”, zniknięcie i powrót GPS oraz zegarów po zmianie biegu. Sprawdzić też kamerę włączoną na stałe.
4. Uruchomić PlayMode, w tym `DockHelpTests`. W Profilerze sprawdzić alokacje całej klatki przy zmianach wskazówek. Próba z początkującymi i wygląd w ruchu czekają na odbiór producenta.
