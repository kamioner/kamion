# S90 · Fala 95 · Dostawy kafli piecowych do zakładów zduńskich na Podlasiu

Propozycja dla lidera. Wszystkie karty można uruchomić równolegle. MODEL oznacza nazwę z nagłówka. Integracja z grą pozostaje osobnym zadaniem.

Model Game.Gameplay.MODEL w czystym C# z typami zagnieżdżonymi. Dla kursu paletowego najpierw CargoFit.Check(CargoFit.Feature.Pallets, declared). Przy Unknown i Incompatible zwróć werdykt bez wyniku. Poza CargoFit tylko biblioteka standardowa. Wszystkie dane przekazuje wywołujący. Bez mutacji wejść. Rozróżnij błędne dane i niewykonalność. Sprawdź ID, duplikaty definicji, zakresy i przepełnienia. Zachowaj kolejność zdarzeń, remisy po ID ordinal. Jednostki to mm, g, grosze i ciągłe minuty symulacji, przedziały [od, do). Parametry z danych, przykłady WORKING_VALUE.

D102 obowiązuje w całej fali. PLN, stała cena paliwa z danych, nowe oferty stałego klienta po 3 udanych opłaconych dostawach, jedna firma na profil i raport o północy symulacji. Bez zapisu gry, UI, AI, świata, KTL, kierownic i migracji. D107 wymaga testów offline i przygotowania NUnit EditMode do zbiorczego odbioru.

## B-7101 · Jednolity odcień szkliwa · KilnTileShade

Wybierz jeden wypał pokrywający cały wykaz kształtów. Minimalizuj nadwyżkę sztuk wymaganych kształtów. Sprawdź remis i zapas wystarczający dopiero po niedozwolonym połączeniu wypałów.

## B-7102 · Lustrzane narożniki · KilnTileCorners

Zlicz kompletne pary lewych i prawych narożników osobno dla każdego wzoru. Zwróć braki stron względem zamówienia i niewykorzystane sztuki. Sprawdź przeciwne nadwyżki różnych wzorów.

## B-7103 · Ciągłość fryzu · KilnTileFrieze

Porównaj kolejność motywów z cyklicznym wzorcem od dowolnego przesunięcia. Wskaż najmniejsze pasujące przesunięcie albo najdłuższy zgodny prefiks i indeks rozbieżności. Sprawdź powtórzony motyw początkowy i przejście przez koniec wzorca.

## B-7104 · Przekładki w skrzyni · KilnTileSpacers

Pakuj po kolei kafle o różnych grubościach. Dolicz dwie maty na skrzynię i przekładkę tylko między sąsiadami. Otwórz kolejną skrzynię po wyczerpaniu głębokości. Sprawdź styk i pojedynczy zbyt gruby kafel.

## B-7105 · Prześwit nad reliefem · KilnTileRelief

Przypisz każdemu kaflowi jedną wolną komorę według wymaganej wysokości z luzem. Zacznij od najwyższego i wybieraj najmniejszą wystarczającą komorę. Sprawdź dokładne dopasowanie i brak miejsca bez częściowej rezerwacji.

## B-7106 · Kontrola masy skrzyń · KilnTileTare

Porównaj odczyt brutto z tarą i sumą mas sztuk według typu. Zwróć podpisaną różnicę oraz listę skrzyń poza tolerancją bezwzględną. Sprawdź obie granice tolerancji i brak typu w katalogu.

## B-7107 · Gotowość partii do odbioru · KilnTileRelease

Wyznacz najwcześniejszą minutę odbioru całego zamówienia jako maksimum terminów zwolnienia partii przez pracownię. Brak zwolnienia blokuje kurs. Sprawdź równoczesne zwolnienia i niezamówioną partię z późniejszym terminem.

## B-7108 · Rezerwacja rampy pracowni · KilnTileRamp

Znajdź pierwszą ciągłą lukę na załadunek po przyjeździe w godzinach pracy. Scal zajęte przedziały niezależnie od kolejności. Sprawdź lukę dokładnej długości, zagnieżdżone rezerwacje i brak terminu.

## B-7109 · Wniesienie skrzyni do warsztatu · KilnTileDoor

Sprawdź przejście przez ciąg prostokątnych otworów bez przechylania, z jednym ustawieniem na całą drogę. Dopuszczaj obrót podstawy o 90 stopni przed wejściem. Zwróć możliwe ustawienia. Sprawdź otwory wymagające sprzecznych ustawień.

## B-7110 · Kolejność rozładunku u zdunów · KilnTileStacks

Dla stosów podanych od góry i ustalonego planu postojów wykryj pierwszy kafel blokujący wcześniejszą dostawę poniżej. Zwróć parę ID i numer stosu. Sprawdź sąsiadów na ten sam postój i blokadę przez kilka warstw.

## B-7111 · Plomby skrzyń · KilnTileSeal

Odtwórz stan plomb po założeniu, kontrolowanej wymianie ze wskazaniem starej plomby i odbiorze. Wskaż pierwszą niezgodność bez zmiany poprzedniego stanu. Sprawdź ponowne użycie zdjętej plomby i odbiór obcej skrzyni.

## B-7112 · Szkody po przewozie · KilnTileCracks

Porównaj zbiory ID uszkodzonych kafli przy nadaniu i odbiorze z manifestem. Oddziel nowe pęknięcia od wcześniejszych i znikających zgłoszeń. Sprawdź nieznane ID i identyczne protokoły.

## B-7113 · Zapas na wymianę · KilnTileReserve

Przydzielaj zapas do reklamacji w kolejności zgłoszeń tylko dla zgodnego wzoru, strony i wypału. Dopuszczaj częściową realizację i pokaż niedobory. Sprawdź wyczerpanie ostatniej sztuki i niezgodny odcień z innego wypału.

## B-7114 · Kaucja za zwrot skrzyń · KilnTileDeposit

Oblicz kwotę zwrotu i nadal zablokowaną kaucję według stawek przypisanych przy wydaniu każdej skrzyni. Powtórny skan zwrotu pomiń i zgłoś. Sprawdź obcy numer oraz dwie różne stawki. Bez księgowania.

## B-7115 · Rozliczenie przyjętych zestawów · KilnTileBalance

Dla każdego zamówienia wylicz liczbę pełnych zestawów z zaakceptowanych sztuk według receptury, ogranicz ją zamówioną liczbą i pomnóż przez cenę zestawu. Pokaż resztę sztuk. Sprawdź brak jednego składnika i nadwyżkę pełnego zestawu. Bez wypłaty.
