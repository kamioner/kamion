# Przegląd systemu zleceń po etapach 1–6

Stan kodu `0f3585049`. Zakres zmian z pierwszego rodzica scaleń `56586d79a` (etap 1) i `a10271ec9` (etapy 2–6). Ścieżki z numerami linii odnoszą się do tego stanu. Ustalenia P1–P3 wynikają z analizy statycznej. Występowanie błędów w oddanych graczowi korytarzach pozostaje `UNVERIFIED`.

## P0

Brak ustaleń.

## P1 · Ścisły planer dopuszcza zakaz wjazdu na krawędzi celu

`game/Assets/_Project/Core/Navigation/RoutePlanner.cs:233`, `:250`, `:300`, `:305`. `game/Assets/_Project/UI/Navigation/NavTrip.cs:162`, `:244`. `tools/worldgen/navgraph/build_route_graph.py:489`.

Snap celu szuka wśród wszystkich krawędzi. Wybór krawędzi z `FlagNoTruck` przechodzi warunek `e != ge`, a tryb ścisły sprawdza następnie tylko limity liczbowe i `hgv=destination`. Na syntetycznym grafie z dwiema kolejnymi krawędziami, startem w połowie legalnej pierwszej i celem w połowie drugiej oznaczonej `hgv=no`, bez limitów liczbowych i zakazów skrętu, planer może zwrócić `Ok`. Generator ustawia tę samą flagę m.in. dla `access=no`.

Warunek `e == ge` daje też wyjątek `hgv=destination` na wyjeździe z każdego kafla, choć celem przewozu jest dopiero plac w ostatnim kaflu. Kolejny odcinek może ruszyć po kontynuacji tej drogi, bo inicjalizacja z krawędzi startowej omija filtr `FlagHgvDestination`. Do testu regresji potrzebne są osobne przypadki dla bezwzględnego zakazu przy celu, dojazdu lokalnego do właściwego placu i przejazdu tranzytem po drodze `hgv=destination` przez szew.

## P1 · Legalność odcinków nie gwarantuje przejezdności połączenia

`game/Assets/_Project/UI/Navigation/NavTrip.cs:158`, `:238`, `:325`. `game/Assets/_Project/Core/Navigation/RoutePlanner.cs:31`, `:214`, `:233`.

Punkty wejścia i wyjścia leżą nominalnie po 3 m od szwu, ale A* niezależnie dopasowuje je w promieniach 60 m i 80 m. Kryterium powodzenia wymaga legalnej trasy w każdym grafie. Brakuje sprawdzenia, czy końcowe krawędzie tworzą jeden przejazd w poprawnym kierunku. Można to wykazać testem dwóch kafli z rozdzielonymi jezdniami i przesuniętym punktem szwu, przy którym koniec i początek dopasują się do przeciwnych jezdni. `Compose` doda pomiędzy nimi prostą i na tej prostej nie sprawdzi dostępności, kierunku ani limitów. Test powinien porównać dopasowane krawędzie po obu stronach szwu oraz odrzucić brak przejazdu między nimi.

## P2 · Zmiana zestawu pozostawia wcześniej zaplanowane odcinki

`game/Assets/_Project/UI/Navigation/NavigationService.cs:205`, `:259`, `:279`, `:539`. `game/Assets/_Project/Vehicle/Physics/CombinationModel.cs:109`.

Masa jest pobierana przy starcie i przy przeplanowaniu po zjeździe. Sam wyjazd na kolejny kafel składa zapisaną trasę. Jeżeli po akceptacji przewozu wzrośnie masa i gracz pozostanie na trasie, GPS nadal może prowadzić przez odcinek zaakceptowany dla poprzedniej masy. Przeplanowanie po zjeździe sprawdza tylko bieżący odcinek, więc może zachować nielegalną dalszą część. W trakcie jazdy po trasie ostrzeżenia również czytają zapisane przekroczenia z planu. Istniejący test podmienia masę i wywołuje `PlanLeg` bezpośrednio, pomijając ścieżkę aktualizacji serwisu. [NavTripTests.cs:143](../../game/Assets/_Project/Tests/PlayMode/NavTripTests.cs#L143)

## P2 · Przerwanie przewozu kasuje zapamiętany zwykły cel

`game/Assets/_Project/Gameplay/NavStreamFollower.cs:192`. `game/Assets/_Project/UI/Navigation/NavigationService.cs:209`, `:473`, `:494`, `:544`. `game/Assets/_Project/UI/Navigation/FullMapView.cs:352`.

Wybranie zlecenia pozostawia poprzedni wpis `nav.trip` dzięki `remember: false`. Wyjazd poza korytarz albo brak legalnego przeplanowania kończy zlecenie przez `EndTrip(true)`, nadpisując poprzedni cel wartością `-`. Po ponownym uruchomieniu GPS uruchomi się bez poprzedniego celu. Pełna mapa po takim przerwaniu widzi `HasPin == false` i pokazuje wskazówkę wyboru punktu, przez co kierowca nie dostaje przyczyny przerwania.

## P2 · Otwarcie mapy wykonuje synchronicznie pełne planowanie ofert

`game/Assets/_Project/UI/Navigation/FullMapView.cs:148`. `game/Assets/_Project/Gameplay/NavStreamFollower.cs:139`, `:158`, `:165`, `:190`. `game/Assets/_Project/UI/Navigation/NavTrip.cs:228`. `game/Assets/_Project/Core/Navigation/RouteGraph.cs:119`.

Otwarcie mapy przed jej pokazaniem wykonuje wszystkie kroki A* każdej pasującej oferty naraz. Wczytuje i parsuje grafy, tworzy planery i bufory ścieżek, po czym odrzuca zbudowaną trasę. Kliknięcie ponawia całą pracę. Najdłuższe definicje mają 24 odcinki. To alokacje w klatce otwarcia lub wyboru, a stałej alokacji podczas jazdy w dodanych ścieżkach nie stwierdziłem statycznie. Koszt w ms i bajtach pozostaje `UNVERIFIED`. Test zerowych alokacji istniejącej trasy omija oba zdarzenia. [NavTripTests.cs:318](../../game/Assets/_Project/Tests/PlayMode/NavTripTests.cs#L318)

## P3 · Testy bramki pomijają rzeczywistą konfigurację scen i wybór w UI

`game/Assets/_Project/Tests/PlayMode/NavTripTests.cs:94`, `:116`. `game/Assets/_Project/Gameplay/NavStreamFollower.cs:128`, `:153`. `game/Assets/_Project/World/Runtime/Streaming/TileSceneSource.cs:33`. `game/Assets/_Project/UI/Navigation/FullMapView.cs:287`.

Testy katalogu podstawiają funkcję dostępności oraz współrzędne zastępcze. Udowadniają, że usunięcie kafla wymaganego przez etap blokuje ofertę. Nie sprawdzają rzeczywistego wariantu High/Low, kafla występującego wyłącznie w korytarzu ani ponownego sprawdzenia przez wybór na mapie. Faktyczna bramka sprawdza nazwę sceny w `Application.CanStreamedLevelBeLoaded`, a źródło bazowe streamera sprawdza indeks konkretnej ścieżki w buildzie. Kod źródła dokumentuje różnicę w obecności aktualnie załadowanego AssetBundle. Podstawowy build korzysta z `BuildTileSource`. Obejścia przy zwykłym braku sceny nie stwierdziłem w analizie statycznej. Test integracyjny powinien przejść od otwarcia mapy do wyboru oferty i sprawdzić dostępność obu wariantów po zmianie dostępności sceny.

## Stan danych i granice

- Przed etapem 1, po etapie 1 i po etapie 6 liczba definicji wynosiła odpowiednio **0 → 3 → 13**, a liczba ofert z odebranym placem **0 → 0 → 0**. W obecnym checkoutcie każdej z 13 ofert brakuje co najmniej jednego wpisu kafla w wersjonowanym `tile_graph.json` i co najmniej jednego pliku `*_route.bytes`. Etap 1–6 wymaga kolejno **14, 14, 23, 8, 17 i 28** scen etapowych. Wszystkie wymagane identyfikatory są w odpowiednich manifestach buildów. Gotowość scen playera pozostaje `UNVERIFIED`; szczegóły w `audyt-katalogu.txt`.
- `TruckLimits.Exceeded` porównuje limity z użyciem ścisłego `<`. Dla 12,00 t oraz 3,70 m równość przechodzi, a istniejący test mostu sprawdza też 12,01 t i 3,71 m w obu kierunkach. Źródło masy w kg jest zaokrąglane w górę do 10 kg, więc 12 001 kg daje 12,01 t w jednostkach grafu. Test mostu wpisuje gotowe liczby całkowite i omija konwersję serwisu. GPS obecnego zestawu używa wysokości 4,00 m (`WORKING_VALUE`) oraz nacisku 11,50 t jako stałych. Limit 12,00 t mostu to `WORKING_VALUE` w ADR 0307. [RouteRestriction.cs:27](../../game/Assets/_Project/Core/Navigation/RouteRestriction.cs#L27), [NavigationService.cs:485](../../game/Assets/_Project/UI/Navigation/NavigationService.cs#L485), [NavRestriction0307Tests.cs:197](../../game/Assets/_Project/Tests/EditMode/NavRestriction0307Tests.cs#L197)
- Cztery obowiązkowe pliki budżetowe GIS dały **63/63** w 89,04 s. Runner .NET zbudował rdzeń i testy, ale Smart App Control zablokował `Tests.dll` (`0x800711C7`). Wykonano 0 testów runnera. Dowody w `weryfikacja.txt`.
- Unity, build świata i VQA High clear/overcast pominięto zgodnie z zakazem uruchamiania Unity w tym zadaniu. Brak PNG i pomiaru GC. Projekt gry i testy pozostały bez zmian.
