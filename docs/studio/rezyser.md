# Dział: reżyser

Stan: 25.12.2026, build #13. Podstawa: cztery zrzuty z `docs/studio/zrzuty/`, kod z gałęzi main, badania w `docs/research/gracze-i-konkurencja.md` i uwagi Astry. **Nikt z działu nie grał.** Odczucie jazdy, dźwięk i płynność są UNVERIFIED. Wiemy tylko, że właściciel ocenił jazdę na placu na 5/5 (D84).

## Werdykt
**To jest dobra jazda bez gry wokół niej.** Kabina, lusterka i prawdziwy układ dróg są powyżej tego, co ma większość małych symulatorów. Ale gracz nie dostaje powodu, żeby ruszyć, nikogo nie spotyka po drodze, a za najtrudniejszy manewr dostaje mały szary pasek. Pierwszy kurs da się skończyć. Drugiego nie ma powodu zaczynać.

Dziś gracz opowie znajomemu: „jest taki symulator z prawdziwym Białymstokiem”.
Ma opowiadać: **„Za wiaduktem jest brama, gdzie musiałem wyjechać szeroko, żeby zmieścić naczepę. Za drugim razem weszła idealnie. I to jest prawdziwe miejsce.”**

## Diagnoza
| Co widać | Dowód | Skutek |
|---|---|---|
| Pierwszy ekran to narzędzie testera. Zaznaczony jest „Plac testowy”, obok „Etap 2”, „1/13”, numer wersji. | `menu.jpg`, `UI/BootMenu.cs` | Gracz nie wie, gdzie jest gra. |
| Najbardziej widoczna droga, „Jedź w tym regionie”, nie prowadzi do kursu. Po starcie celem jest Tykocin, czas przyjazdu to kreska, a naczepa stoi na drodze. | `hud.jpg` | Można jechać długo i nic nie zarobić, nie wiedząc dlaczego. |
| Kurs jest piątym wierszem na liście i jest ucięty. Obok „ETAP2-POWROT”, „Dw678 06”, „Klient: brak danych”. | `card.jpg`, `UI/Skins/DispatchBoard.cs` | Najważniejsza rzecz w grze wygląda na błąd. |
| Nie ma podpowiedzi, jak zwolnić postojowy. Trzeba trzymać hamulec i nacisnąć Spację. | `hud.jpg`, `docs/owner/JAK-GRAC-PC.md` §2.1 | Pierwsza przeszkoda to klawisz, a nie ciężar zestawu. |
| Na żadnym kadrze nie ma innego jadącego pojazdu. Klasy ruchu istnieją, ale żadna scena ich nie uruchamia. | `kurs.jpg`, `Gameplay/Traffic/` | Droga jest dekoracją. |
| Cofanie prowadzi tekst typu „godz. 12 · 8 m · Ustaw ciągnik na linii przodem do flagi”. | `kurs.jpg`, `DeliveryDockAdapter.cs` | Gracz czyta, zamiast patrzeć w lusterka. |
| Koniec to „Potwierdź rozładunek”, dwa wiersze tekstu i „Zamknij”. Kod po wypłacie nie proponuje niczego. | `kurs.jpg`, `DeliveryReceiptView.cs` | Kulminacja znika w sekundę. |
| Kurs powrotny właściwie już jest: `etap2-powrot` kończy się przy węźle Wiadukt, a `etap2-tam` tam się zaczyna. Gra tego nie mówi. | `cargo_trips.authored.json` | Mamy gotową pętlę i ją ukrywamy. |
| **98 z 196 plików rozgrywki nie jest używanych przez żaden inny kod gry**, tylko przez testy albo wcale (np. `FerryGate`, `IceCreamWashQueue`, `FuelStation`, `DockRetry`). | przegląd nazw typów w `Gameplay/`, bez skryptów podpinanych automatycznie | Pracowaliśmy nad regułami, których gracz nigdy nie zobaczy. Liczba jest przybliżona. |

**Czy to jest zabawa?** Prowadzenie: prawdopodobnie tak. Kurs jako całość: jeszcze nie. Brakuje początku, spotkania i finału, a nie kolejnych systemów.

## Co wyciąć
1. **Z menu:** etapy, listę regionów, plac testowy, jakość, limit klatek, oświetlenie i numer wersji. Zostają w ustawieniach albo w trybie testera.
2. **Z ekranu jazdy:** przycisk „Klakson” na PC. Klawisz K zostaje.
3. **Z tablicy ofert:** wiersze „Mońki”, „S8”, „Wasilków”, które nie są pracą. Przenieść do „Jazdy swobodnej”.
4. **Z planu:** nowe klasy reguł bez miejsca na ekranie. Nieużywane zamrozić. Usuwanie to osobna decyzja producenta, bo część może się przydać (`DockRetry`, `FuelStation`, ruch).
5. **Na razie:** etapy 3–6, potrzeby kierowcy, zatrudnianie, mandaty i kary w pierwszym kursie. Najpierw jeden kurs, który chce się powtórzyć.

## 10 pomysłów
Skala 1–5. Radość: więcej znaczy lepiej. Praca i ryzyko: więcej znaczy gorzej. To ocena reżysera, nie pomiar.

| # | Pomysł | Filar | Radość | Praca | Ryzyko |
|---|---|---|---|---|---|
| **1** | **„Przejmij kurs”**: jeden przycisk i siedzisz w załadowanym zestawie, kilka kilometrów od celu. Uczysz się w trakcie zarabiania. | 3 | 5 | 3 | 2 |
| **2** | **„Weszła idealnie”**: obrys miejsca, powtórka od początku cofania, ślad naczepy z góry, duża wypłata i następny kurs na jednym ekranie. | 1, 3 | 5 | 4 | 2 |
| **3** | **„Żywy kilometr”**: kilka aut z naprzeciwka na jednym prostym odcinku i trzy wskazówki dyspozytora oparte na prawdziwych miejscach. | 2 | 5 | 4 | 4 |
| 4 | Kurs z pamięci: ta sama trasa bez GPS za premię. | 2, 3 | 4 | 2 | 1 |
| 5 | Klient, który pamięta: po 3 udanych dostawach (D102) daje trudniejszą rampę i lepszą stawkę. | 3 | 4 | 3 | 2 |
| 6 | Pogoda i pora dnia wynikają z kursu, a nie z menu: deszcz, zmierzch, świt. | 1, 2 | 4 | 3 | 3 |
| 7 | Mapa przejechanych dróg: zapala się każda ulica, którą jechałeś. | 2 | 4 | 3 | 1 |
| 8 | Naczepa opowiada: puste i pełne 24 t czuć i słychać inaczej, studzienka stuka kolejno pod osiami. | 1 | 4 | 3 | 3 |
| 9 | Pierwszy własny zakup: drobiazg do kabiny za zarobione pieniądze, widoczny w każdej minucie. | 3 | 3 | 3 | 1 |
| 10 | Zdjęcie z trasy: pauza, wolna kamera, podpis z nazwą miejsca i ładunku. | 2 | 3 | 2 | 1 |

### Wybrane 3
- **Nr 1**, bo bez niego nikt nie zobaczy reszty.
- **Nr 2**, bo to jest nasza historia do opowiedzenia, a w danych czeka już kurs powrotny.
- **Nr 3**, bo pusta droga podważa filar „miejsce, które żyje”. Ryzyko jest największe, dlatego zaczynamy od kilometra prostej, bez skrzyżowań.

Zaraz po nich nr 4: jest tani i zamienia skalę 1:1 w umiejętność.

## Idealne pierwsze 15 minut
Wszystkie czasy, odległości i kwoty to **WORKING_VALUE** do sprawdzenia w grze.

### Założenie: krótszy pierwszy kurs
`etap2-powrot` ma 10,13 km. Na zrzutach czas jazdy przy wypłacie wynosi około 18 minut (słabo czytelny kadr, prawdopodobnie przejazd sterownikiem testowym), czyli wypłata wypada po 15. minucie. Dlatego pierwszy kurs to **ostatnie ok. 4–5 km tej samej trasy**, z tą samą rampą. Start wypada w okolicy kafla `dw678-03`. Ta odległość jest oszacowana z punktów łączenia kafli, nie z przebiegu drogi.

Powód w świecie gry: zmiennik skończył swój czas pracy, a Ty przejmujesz załadowany zestaw. To także uczciwie tłumaczy, czemu naczepa jest już podpięta.

Do sprawdzenia: miejsce, gdzie zestaw może legalnie i wiarygodnie stać (dział swiat); osobny wpis kursu z własnym punktem odbioru, bo gra wymaga dziś przyjęcia zlecenia w promieniu 28 m od niego (kariera); pełny przejazd do wypłaty (producent).

### Krok po kroku
| Czas | Co widzi i robi gracz | Co gra pokazuje lub mówi | Buduje | Po czym poznamy, że działa |
|---|---|---|---|---|
| **0:00–0:20** Menu | Prawdziwy kadr z gry. Zaznaczony jeden duży przycisk. | Nowy gracz: **„Pierwszy kurs”**. Powracający: **„Kontynuuj”** z miejscem, ładunkiem i saldem. Niżej: Jazda swobodna, Ustawienia, Wyjście. | interfejs | Enter wystarcza, żeby zacząć. Nie ma słów „etap”, „test” ani numeru wersji. |
| **0:20–0:45** Karta kursu | Jedna karta, bez listy. | „Opakowania zwrotne, 24 t. Przejmij zestaw od zmiennika i odstaw go do magazynu przy węźle Wiadukt.” Dystans, orientacyjny czas, kwota (propozycja 120 zł). Mapa pokazuje **całą** trasę z punktami A i B. Przycisk „Jadę”. | kariera, interfejs | Gracz po 5 sekundach umie powiedzieć: co, dokąd, za ile. |
| **0:45–1:30** Kabina | Siedzi w fotelu, silnik pracuje na wolnych obrotach. Droga przed nim jest wolna. | Dyspozytor, tekstem: „Zestaw jest Twój. Jedź spokojnie, nikt Cię nie goni.” Potem **jedna** podpowiedź z klawiszem używanego urządzenia: „Trzymaj **S** i naciśnij **Spację**, żeby zwolnić postojowy”. Znika po wykonaniu. | pierwsza-godzina, jazda | Gracz rusza w ciągu 45 s od wejścia do kabiny. |
| **1:30–3:00** Ciężar | Rusza prosto, bez skrętu przez pierwsze 300 m. Czuje powolny rozpęd i zmianę biegów. | „Do 24 ton hamuje się wcześniej, niż myślisz.” Spokojny odcinek na próbne hamowanie, bez polecenia i bez oceny. | jazda, swiat | Żaden napis nie zasłania drogi. Gracz hamuje choć raz przed pierwszym zakrętem. |
| **3:00–6:00** Żywa droga | Jedzie 50–70 km/h, zależnie od znaków. Z naprzeciwka mija go kilka aut, mniej więcej co 20–40 s. | Minimapa i następny manewr. Raz wskazówka dyspozytora oparta na sprawdzonym miejscu, np. „Za wiaduktem trzymaj się prawej”. | swiat, silnik | Zero stłuczek z winy komputera. Gracz pamięta choć jedno miejsce. |
| **6:00–8:00** Łuk i węzeł | Pierwszy ciasny łuk. W lusterku widzi, jak naczepa ścina. | 200 m wcześniej: „Wyjedź szeroko, naczepa zetnie zakręt.” Bez kary za krawężnik. | jazda, swiat | Zestaw mieści się bez wjazdu na przeciwny pas (D94). |
| **8:00–9:00** Brama | Rozpoznaje zakład i właściwy wjazd. | „To ta brama.” GPS zwija się do małej informacji. Numer rampy jest na budynku i na ekranie. Gra zapisuje **punkt powrotu**. | swiat, interfejs | 4 z 5 osób trafia we wjazd za pierwszym razem. |
| **9:00–12:30** Cofanie | Ustawia się w narysowanym miejscu, wrzuca R, patrzy w lusterka. | Na asfalcie obrys miejsca dla naczepy, bez kodów i „godziny 12”. Zawsze dostępne: **„Spróbuj od nowa”** (powrót do punktu startu manewru) i po drugiej próbie **„Oddaj placowemu”** (bez premii za manewr). | jazda, pierwsza-godzina | Każdy dojdzie do wypłaty. Co najmniej połowa robi to sama. |
| **12:30–13:30** Finał | Staje, zaciąga postojowy, potwierdza. Słychać uderzenie o odboje i rozładunek. | Kamera na 3–4 s pokazuje zestaw przy rampie, potem **ślad kół naczepy z góry**. Przycisk pominięcia od razu. | jazda, interfejs | Gracz widzi, gdzie uratował manewr. |
| **13:30–14:15** Wypłata | Jeden ekran. | Duże **+120 zł**, saldo, nazwa firmy, „Dostarczono 24 t”, wynik manewru. „Zapisano” dopiero po prawdziwym zapisie. | kariera, interfejs | Gracz bez patrzenia umie powiedzieć, ile zarobił. |
| **14:15–15:00** Haczyk | Ten sam ekran proponuje dalszą pracę. | **„Palety do zakładu przy DW678, 251 zł. Załadunek dwie bramy dalej.”** Dopisek: „Wracasz drogą, którą już znasz”. Przyciski: „Biorę” i „Wystarczy na dziś”. | kariera | Trzy z pięciu osób same klikają „Biorę”. |

„Dwie bramy dalej” to przykład. Prawdziwy opis musi wynikać z miejsca. Punkt odbioru `etap2-tam` leży przy celu poprzedniego kursu, ale dojazd zestawem jest UNVERIFIED.

### Zasady dla całych 15 minut
- W danej chwili widać najwyżej **jedno** polecenie. Znika po wykonaniu i nie wraca, jeśli gracz już to umie.
- Kolejność ważności: droga, lusterka, następny manewr, reszta.
- Bez kar, mandatów, głodu i limitu czasu. Stłuczka kończy się powrotem na drogę, nie końcem kursu.
- Pierwszy przejazd w pogodny dzień. Deszcz i zmierzch zostają jako nowość na kolejne kursy.
- Wszystko da się zrobić klawiaturą i padem, bez myszy.
- Głos: na start tekst. Nagranie dyspozytora wymaga zgody właściciela, bo D96 obejmuje tylko nawigację.

### Próba z ludźmi
Pięć osób, które nie widziały gry, bez podpowiadania. Do ustalenia z właścicielem, kto. Dział `gracze` robi wcześniej próbę na zrzutach, ale to nie zastępuje ludzi.

| Pytanie | Cel |
|---|---|
| Zaczyna kurs w ciągu minuty | 4 z 5 |
| Rusza bez pomocy | 4 z 5 |
| Dochodzi do wypłaty w 20 minut | 4 z 5 |
| Sam bierze drugi kurs | 3 z 5 |
| Zapytany następnego dnia, opowiada o konkretnym miejscu lub manewrze | 3 z 5 |

Ostatni wiersz jest najważniejszy. Jeśli nie wyjdzie, nie rozszerzamy mapy, tylko poprawiamy ten kurs.

## Uwagi Astry
Źródło: `artifacts/studio/astra/rezyser.md`. Astra widziała tylko obrazy.

| Uwaga | Decyzja | Powód |
|---|---|---|
| Start przypomina konfigurator | przyjęta | Potwierdza to `BootMenu.cs`. |
| Dwie ręcznie napisane oferty z dystansem i czasem | przyjęta, zmieniona | W pierwszym kursie jedna karta. Dwie oferty od drugiego kursu. |
| Zdjęcie najtrudniejszego miejsca na karcie | odłożona | Najpierw poprawna mapa całej trasy. Kadr z gry można dodać później. |
| Mapa ma pokazać całą trasę | przyjęta | `card.jpg` pokazuje tylko okolicę startu. |
| GPS konkuruje ze światem | przyjęta częściowo | Zwijamy go na placu. Na drodze zostaje, bo nowy gracz go potrzebuje. |
| Finał ma rangę komunikatu | przyjęta | Potwierdza to `DeliveryReceiptView.cs`. |
| Animowana brama magazynu w finale | odłożona | Brama ma osobne zlecenie w toku. Finał nie może na nią czekać. |
| „Tę bramę znam”: ta sama brama, inny układ placu | przyjęta na później | Dobra kontynuacja po pomyśle nr 5. |
| Wskazówki „po miejscowemu” | przyjęta | Część pomysłu nr 3. Każde miejsce musi być sprawdzone. |
| Ślad manewru | przyjęta | `ReverseTrace.cs` robi podobną rzecz, ale tylko na placu testowym. Przeniesienie pod prawdziwą rampę to osobna praca. |
| Wyciąć wybór etapu z menu | przyjęta | Zostaje w trybie testera. |
| Trzy dni na reżyserię jednego kursu | kierunek przyjęty, termin odrzucony | Astra nie widziała kodu. Trzeba też zbudować nowy początek trasy i odnowić licencję Unity. |
| Skala 1:1 sama nie jest zabawą | przyjęta | Zgadza się z badaniem: On The Road miało prawdziwe dane i mieszane oceny. |

**W czym zgadzają się działy:** menu bez etapów, zlecenie bez nazw technicznych, podpowiedź przy postojowym, mapa całej trasy i większy finał wracają w większości raportów Astry. Przycisk „Klakson” wskazały trzy. To idzie na początek kolejki.

## Czego nie sprawdzono
- Samej gry w ruchu, dźwięku, płynności i przejazdu skróconym kursem.
- Miejsca startu, prawdziwych punktów orientacyjnych i numerów ramp.
- Czy 15 minut wystarcza nowej osobie na klawiaturze.
- Czy druga połowa plików rozgrywki, ta do której coś się odwołuje, naprawdę działają w grze. Nie sprawdzano tego w playerze.
