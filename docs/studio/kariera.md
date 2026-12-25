# Dział: kariera

Stan: 25.12.2026. Podstawa: kod z gałęzi main, zrzuty z `docs/studio/zrzuty/`, `docs/studio/rezyser.md`, uwagi Astry. **Nikt z działu nie grał.** Kwoty, progi i odległości to WORKING_VALUE.

## Werdykt
**Do tej pory nie było po co brać następnego kursu.** Kod umiał policzyć firmę, ale gracz widział jeden wiersz z kwotą i przycisk „Zamknij”. Następny załadunek leży na tym samym placu, a gra o tym nie mówiła.

## Co jest w kodzie, a czego gracz nie widział
| Co | Stan w kodzie | Co widział gracz przed zmianą |
|---|---|---|
| Księga dostaw i saldo | działa, zapis z sumą kontrolną i kopią | kwota i saldo w jednym wierszu |
| Księga paliwa i cena z danych (`FuelLedger`, `EconomySettings`) | działała tylko w testach, nic jej nie wywoływało | nic, paliwo było darmowe |
| Zysk z kursu (`TripNetSummary`) | tylko testy | nic |
| Stały klient po 3 dostawach (`CustomerOffers`, `ClientProgress`) | tylko testy, a w danych nie było żadnej oferty do otwarcia | nic |
| Nazwy klientów | brak | „Klient: brak danych” |
| Kurs powrotny | dane gotowe: odbiór `etap2-tam` leży 49 m od rampy `etap2-powrot` | nic |
| Raport dnia (`DailyStatement`) | tylko testy, gra nie zapisuje daty | nic |
| Zużycie, droga, czas jazdy | liczy je komputer pokładowy, w pamięci do końca sesji | zegary w kabinie |
| Czystość jazdy (stłuczki, krawężniki) | **gra tego nie mierzy** | nic, dlatego na ekranie wypłaty też tego nie ma |

## 10 pomysłów
Skala 1–5. Radość: więcej znaczy lepiej. Praca i ryzyko: więcej znaczy gorzej.

| # | Pomysł | Radość | Praca | Ryzyko |
|---|---|---|---|---|
| **1** | **Wypłata z następnym kursem na jednym ekranie** | 5 | 3 | 2 |
| **2** | **Stały klient: po 3 dostawach pełny zestaw 40 t za lepszą stawkę** | 4 | 2 | 2 |
| **3** | **„Przejmij zestaw”: krótki pierwszy kurs** | 5 | 2 | 3 |
| 4 | Kurs z pamięci: bez GPS za premię | 4 | 2 | 1 |
| 5 | Premia za czyste cofanie (wymaga pomiaru dotknięć i prób) | 4 | 3 | 2 |
| 6 | Pusty powrót jako wybór: droższy kurs tam, skąd nie ma ładunku | 4 | 3 | 2 |
| 7 | Klient pamięta: jedno zdanie o poprzedniej dostawie | 3 | 2 | 1 |
| 8 | Pierwszy zakup: drobiazg do kabiny | 3 | 3 | 1 |
| 9 | Umowa na trzy kursy z premią na końcu | 3 | 3 | 2 |
| 10 | Raport tygodnia firmy | 2 | 3 | 2 |

**Wybrane: 1, 2, 3.** Pierwszy i drugi są zbudowane. Trzeci jest gotowy w danych i czeka na miejsce startu. Następny w kolejce powinien być nr 4.

## Zbudowane: ekran wypłaty
1. Duża kwota, ładunek, paliwo, zysk, droga i czas. Czego gra nie wie, tego nie pokazuje.
2. Firma, saldo i „Zapisano”. Napis pojawia się dopiero po ponownym odczytaniu wypłaty z pliku.
3. Cel u klienta z konkretną ofertą, np. „Składnica Podwiadukt: 1 z 3 dostaw. Jeszcze 2 i dostaniesz zlecenie: pełny zestaw opakowań → magazyn przy węźle Wiadukt za 295,00 zł.”
4. Następny kurs z kwotą, klientem i odległością do załadunku. Przyciski „Biorę” i „Wystarczy na dziś”.

**„Biorę” nie przyjmuje kursu od razu.** Gra wymaga postoju do 28 m od punktu odbioru, a po rozładunku ciągnik stoi trochę dalej (szacunek z danych: brakuje kilkunastu metrów). Dlatego ekran zamienia się w jeden wiersz „Załadunek: 15 m, przed Tobą.”. Gdy zestaw stanie na miejscu, kurs przyjmuje się sam, tymi samymi zasadami co na tablicy.

**„Wystarczy na dziś” zamyka ekran i nie wychodzi do menu.** Oferta zostaje na tablicy. Producent może to zmienić.

**Paliwo naprawdę kosztuje.** Firma dolewa zużyte litry po cenie z danych (D102), więc saldo rośnie o zysk, a nie o całą kwotę. Szczegóły: `docs/adr/DRAFT-studio-kariera-wyplata.md`.

## Klienci
Nazwy są zmyślone. Jedno zbiorcze wyszukiwanie w sieci nie pokazało takich firm, ale to nie jest sprawdzenie w rejestrze firm (UNVERIFIED).

| Klucz w danych | Nazwa | Opis |
|---|---|---|
| `magazyn-wiadukt` | Składnica Podwiadukt | Zbiera puste opakowania i odsyła je z nowymi paletami. |
| `zaklad-dw678` | Skrzyniarnia Zagajna | Składa skrzynie i naprawia palety. Rampa od zachodu. |
| `zaklad-wiadukt` | Tłocznia Łoskot | Tłoczy blachę na zmiany. Palety schodzą im każdego dnia. |
| `plac-tykocin` | Materiały Nadnarewka | Skład budowlany za Narwią. Najdłuższa trasa w okolicy. |
| `baza-bialystok` | Przeładownia Narożna | Przyjmuje palety zwrotne z całego Podlasia. |

Klient to **odbiorca** kursu, bo tak liczą go istniejące dane (`companyId`).

## Pierwsze 10 kursów
Tylko trasy, które są w danych i w buildzie #13. Kwoty przed paliwem.

| Kurs | Zlecenie | Kwota | Co nowego |
|---|---|---|---|
| 1 | Opakowania zwrotne → Składnica (10,1 km) | 246 zł | Pierwsza rampa. Po włączeniu „Przejmij zestaw”: 4,5 km i 120 zł. |
| 2 | Palety → Skrzyniarnia (10,9 km) | 251 zł | Ta sama droga w drugą stronę, inna rampa. |
| 3–4 | Powrót i tam | 246 + 251 zł | Licznik klienta: 2 z 3. |
| 5 | Opakowania → Składnica | 246 zł | Trzecia dostawa: Składnica otwiera pełny zestaw. |
| 6 | Palety → Skrzyniarnia | 251 zł | Trzecia dostawa: Skrzyniarnia też. |
| 7–10 | **Wybór przy każdym załadunku:** 24 t albo pełne 40 t | 246–251 albo 295–300 zł | Lżej i łatwiej albo o ok. 20% więcej. |

Suma przy pełnych zestawach: 2681 zł, przy samych lekkich 2485 zł. Test `TenCoursesOpenBothRegularOffers` przechodzi tę kolejność na prawdziwej księdze. Paliwa nie zmierzono w grze. Przy 30 l/100 km (wartość robocza z kabiny) byłoby to ok. 20 zł na kurs.

**Uczciwie:** to jedna droga i jeden wybór. Wystarczy na sprawdzenie, czy ktoś bierze drugi kurs, ale nie na tydzień gry. Następny prawdziwy wybór dają Bacieczki (9,7 km, 243 zł) i Jeżewo (37,6 km, 445 zł), gdy ich drogi wejdą do buildu: krótko i spokojnie albo daleko i drożej.

## „Przejmij zestaw”
Plik `career.authored.json`, sekcja `takeovers`, `enabled: false`. Trasa zaczyna się na kaflu `dw678-03`, a rampa i miejsce ustawienia są te same co w `etap2-powrot`. Kwota 120 zł.

Wpisany punkt startu (774209,6; 586931,3, kierunek 100,8°) leży na osi drogi dokładnie 4,5 km przed celem, zmierzone na grafie tras. **To nie jest sprawdzone miejsce postoju.**

Przed włączeniem potrzebne:
- świat: miejsce, gdzie zestaw może stać, i pierwsze 300 m bez skrętu;
- producent: start sceny na `dw678-03` i pełny przejazd do wypłaty;
- interfejs: przycisk „Pierwszy kurs” prowadzący do `przejmij-zestaw`.

## Uwagi Astry
Źródło: `artifacts/studio/astra/kariera.md`. Astra widziała tylko obrazy.

| Uwaga | Decyzja | Powód |
|---|---|---|
| Anonimowy klient | przyjęta, zrobiona | Kod nie miał żadnych nazw. |
| 246 zł bez kontekstu | przyjęta częściowo | Po kursie jest paliwo i zysk. Prognozy na karcie zlecenia nie ma, bo zużycia jeszcze nikt nie zmierzył w grze. |
| Tablica odjazdów zamiast rynku ofert | przekazana | Wygląd tablicy robi `interfejs`. |
| Wypłata kończy emocje | przyjęta, zrobiona | To główna rzecz z tej porcji. |
| Start bez tożsamości zawodowej | przekazana | „Kontynuuj” z saldem robi `interfejs`. |
| Pusty powrót jako decyzja | odłożona | Przy jednej drodze nie ma czego wybierać. Wraca razem z Jeżewem. |
| Klient pamięta bramę, trudniejsza rampa | przyjęta, zmieniona | Zamiast nowej rampy cięższy zestaw. Druga rampa wymaga pomiaru w terenie. Próg to 3, a nie 2, bo tak mówi D102. |
| Stała robota kontra giełda | odłożona | Za mało tras. |
| Wyciąć „ETAP2-POWROT” | przekazana | Robi to `interfejs`. Nowy ekran nie pokazuje kluczy. |
| Pętla na DW678 z ofertą przy rozładunku | przyjęta, zrobiona | Bez dwóch konkurencyjnych wyjazdów na start, bo mamy jedną drogę. |

## Co obejrzeć w grze
1. Kurs `etap2-powrot` do wypłaty: czy ekran mieści się i nie zasłania więcej, niż trzeba, w obu skórkach.
2. „Biorę” klawiaturą, padem i myszą. Czy Spacja (postojowy) nie naciska przypadkiem przycisku.
3. Podjazd kilkanaście metrów, postój, samoczynne przyjęcie `etap2-tam`, załadunek i trasa w GPS.
4. Czy saldo rośnie o zysk i czy po ponownym uruchomieniu jest takie samo.
5. Po 3 dostawach dla jednego klienta: oferta 40 t na ekranie i na tablicy, przejazd i rozładunek.
6. Wczytanie gry po wypłacie: ekran „Ostatni kurs”. Wczytanie w trakcie kursu: dopisek „od wczytania gry”.
7. Nazwy klientów na karcie zlecenia.

## Czego nie sprawdzono (UNVERIFIED)
- Niczego nie uruchomiono w Unity: wygląd, fokus, pad, przyjęcie drugiego kursu i załadunek.
- Czy ciągnik po rozładunku stoi poza promieniem 28 m, i o ile.
- Jazda i cofanie z 40 t. Sprawdzono tylko, że GPS wyznacza dozwoloną trasę.
- Prawdziwe zużycie paliwa na kurs.
- Połączenie z gałęziami innych działów (niżej).

## Łączenie z innymi gałęziami
Próbne połączenie (`git merge-tree`) z `codex-integ-gra-s25` przechodzi bez konfliktów. Ze `studio-interfejs` (a5c699a273, zawiera `pierwsza-godzina`) są trzy konflikty:

| Plik | Co zostawić |
|---|---|
| `DeliveryDockAdapter.cs`, `Show` | Wersja z tej gałęzi (`Finale.Show`). W `Update` interfejsu klawisz potwierdzenia ma prowadzić do nowego ekranu: `PcInputBridge.Confirm = visible ? confirm : Finale.Waiting ? Finale.Confirm : null;`. Ich przycisk „Następne zlecenie” przestaje być potrzebny, bo zastępuje go „Biorę”. |
| `DrivingLabBootstrap.cs` | Sortowanie z interfejsu, ale lista z `CareerCatalog.LoadTrips().trips`. |
| `LoopTests.csproj` | Obie listy plików. |

Poza konfliktami:
- `FirstCourseCoach.StartCourse` i `Station.cs` muszą czytać `CareerCatalog.LoadTrips()`. Inaczej nie znajdą `przejmij-zestaw` ani ofert stałego klienta.
- Włączenie krótkiego kursu to wtedy dwie zmiany w danych: `enabled: true` w `career.authored.json` i `courseId: "przejmij-zestaw"` w `first_course.authored.json`.
- Nazwy klientów daje `CareerCatalog.Terms`. Ma pierwszeństwo przed pustą listą `clients` w `place_names.authored.json`.

## Fala 5 · PLAN 13 · Kurs z pamięci (26.12.2026)

Na tablicy i przy następnym zleceniu na ekranie wypłaty są dwa warianty tej samej pracy. Po dwóch rozliczonych dostawach w danym kierunku można jechać z GPS za zwykłą stawkę albo z pamięci za **30 zł więcej** (WORKING_VALUE). Domyślnie zostaje GPS. Zestawy 24 t i 40 t na tej samej drodze dzielą postęp. Powrót i skrócone przejęcie liczą się osobno. Próg stałego klienta z D102 pozostaje bez zmian.

Klient podaje ostatnią zapłaconą kwotę, np. „Za ostatnią dostawę zapłaciliśmy 276 zł.” Liczy się ostatnie rozliczenie tej firmy u tego odbiorcy, razem z ewentualną premią, przed kosztami paliwa. Bez takiego wpisu zdanie znika.

Premia obowiązuje od przyjęcia ładunku. Podgląd na karcie i dojazd po ładunek są dozwolone. W trasie milknie głos, znika mapa w kabinie, a w miejscu minimapy jest przycisk. **N**, kliknięcie przycisku lub otwarcie mapy przywraca GPS i odbiera wyłącznie premię za bieżący kurs. Zostają ostrzeżenia drogowe na HUD i pomoc przy rampie. Wypłata pokazuje kwotę łączną i objaśnia premię.

Księga czyta wersje 1–3. Wersja 4 zapisuje stan premii pod identyfikatorem konkretnej dostawy. Włączenie GPS aktualizuje księgę i kopię od razu. Starszy zapis pozycji nie przyznaje ponownie premii. Przy błędzie zapisu GPS nadal działa, gra ponawia zapis i rozlicza kurs bez premii. Awaria procesu przy niedostępnym dysku przed udanym ponowieniem może pozostawić wcześniejszy stan.

### Co obejrzeć w grze · UNVERIFIED

1. W obu skórkach przejechać cztery pełne kursy na przemian. Przy piątym sprawdzić oba przyciski i zdanie klienta. Dla opakowań zwrotnych oczekiwana stawka to 246 zł, z pamięci 276 zł przed paliwem.
2. Wybrać kurs z pamięci z wypłaty, podjechać po ładunek i wznowić grę w trasie. Sprawdzić ciszę, ekran kabiny, brak strzałek, ostrzeżenia i cofanie. Po wypłacie sprawdzić saldo oraz wpis klienta na następnej karcie.
3. Powtórzyć z tablicy. Osobno sprawdzić N, kliknięcie i mapę otwieraną Enterem podczas jazdy. Zapis i wznowienie po mapie mają zachować GPS i stawkę podstawową. Porzucenie zostawia saldo i ostatnią dostawę bez zmian.
4. Sprawdzić fokus klawiatury i pada, czytelność obu skórek, powrót głosu i płynność w profilerze. Test PlayMode otwierania mapy skompilowany, bez uruchamiania Unity.

### Sprawdzone poza grą

Kompilator C# z bibliotekami Unity 6000.3.28f1 przyjął kod gry i test mapy. `dotnet test` dał 112/112 w loop-runner, 60/60 w hud-runner i 280/281 w nav-runner. Jedyny test wymagający treści WAV przeszedł osobno z lokalnymi nagraniami i manifestem tej gałęzi w katalogu tymczasowym. W drzewie pracy są wskaźniki LFS. Testy .NET zmierzyły 0 B dla sprawdzania trybu i tekstu dojazdu do załadunku.
