# S86 · Fala 91 · Dostawy do podlaskich kręgielni

Propozycja dla lidera. Gracz wozi wyposażenie torów na paletach, a w drodze powrotnej odbiera sprzęt do regeneracji. Integrację z grą zaplanować osobno.

Model Game.Gameplay.MODEL w czystym C# z typami zagnieżdżonymi. Dla kursu wywołaj CargoFit.Check(CargoFit.Feature.Pallets, declared). Przy Unknown lub Incompatible zwróć werdykt bez wyniku operacji. Poza CargoFit tylko biblioteka standardowa. Wszystkie dane przekazuje wywołujący. Bez zależności między kartami i zmian wejść. Odróżnij błędne dane od niewykonalności, kontroluj powtórzone ID definicji, zakresy i przepełnienia. Zachowaj kolejność zdarzeń, remisy rozstrzygaj po ID ordinal. Jednostki to mm, g, grosze i ciągłe minuty symulacji. Okna [od, do) pozwalają zakończyć obsługę na granicy. Parametry z danych, przykłady WORKING_VALUE.

D102 obowiązuje w całej fali. PLN, stała cena paliwa z danych, nowe oferty stałego klienta po 3 udanych opłaconych dostawach, jedna firma na profil i raport o północy symulacji. Bez zapisu gry, UI, AI, świata, KTL, kierownic i migracji. D107 wymaga testów offline i przygotowania NUnit EditMode do zbiorczego odbioru.

## B-6701 · Kompletacja par torów · BowlingLanePairs

Oblicz liczbę pełnych par torów według receptury części wspólnych i części na pojedynczy tor. Wskaż wszystkie ograniczające części. Sprawdź nieparzysty zapas i brak wspólnego sterownika.

## B-6702 · Panele jednej serii · BowlingPanelLot

Wybierz jedną serię paneli pokrywającą długość toru całymi panelami z najmniejszym naddatkiem. Sprawdź dokładne pokrycie i zapas wystarczający tylko po zmieszaniu serii.

## B-6703 · Skrzynie na kule · BowlingBallCases

Pakuj kule w podanej kolejności do jednakowych skrzyń. Otwórz kolejną po wyczerpaniu gniazd lub limitu masy brutto z tarą. Sprawdź oba ograniczenia i pojedynczą zbyt ciężką kulę.

## B-6704 · Zestawy kręgli · BowlingPinSets

Podziel zapasy według modelu i klasy zużycia na jednorodne zestawy zadanej liczności. Zwróć zestawy i reszty na grupę. Sprawdź dwie niepełne grupy i wykluczenie uszkodzonych sztuk.

## B-6705 · Buty na otwarcie · BowlingShoePairs

Dla każdego rozmiaru połącz lewe i prawe buty w pary do wysokości zamówienia. Wykaż brak par i pozostałe sztuki obu stron. Sprawdź nadmiar lewych i brak rozmiaru.

## B-6706 · Dobór powrotnika · BowlingReturnUnit

Wybierz najtańszy powrotnik zgodny z interfejsem toru i obsługujący cały wymagany przedział średnic kul. Sprawdź styczne granice i tańszy model pokrywający tylko część zakresu.

## B-6707 · Wjazd do zaplecza · BowlingDoorPassage

Sprawdź przejazd skrzyni w pionie przez ciąg prostokątnych bram przy jednej orientacji podstawy na całą trasę. Uwzględnij luz po bokach i nad skrzynią. Sprawdź konieczny obrót przed wjazdem i zbyt niską bramę.

## B-6708 · Kursy windą towarową · BowlingLiftTrips

Dziel kolejkę palet na maksymalne kolejne grupy mieszczące się w windzie według masy i miejsc. Dolicz czas powrotu tylko między grupami. Sprawdź pustą kolejkę i paletę ponad limit.

## B-6709 · Dostawa przed ligą · BowlingLeagueSlot

Znajdź najwcześniejszy ciągły termin rozładunku po przyjeździe w godzinach pracy poza rezerwacjami ligi. Sprawdź nakładające się blokady i zakończenie dokładnie na początku meczu.

## B-6710 · Kolejność rozładunku · BowlingStopAccess

Dla stosów palet podanych od góry i kolejności kręgielni wskaż pierwszy postój, na którym obca paleta zasłania dostawę, oraz ID przeszkody. Sprawdź dwa stosy i kilka palet dla jednej sali.

## B-6711 · Odbiór automatów · BowlingSetterReceipt

Porównaj numery seryjne automatów z manifestem dla sali. Wykaż braki, obce numery i ponowne skany bez podwójnego zaliczenia. Sprawdź powtórkę obcego numeru i pusty odczyt.

## B-6712 · Gotowość torów · BowlingLaneRelease

Zwróć najwcześniejszą minutę gotowości każdego toru po dostawie wszystkich wymaganych modułów i czasie montażu. Jeden moduł wspólny może obsłużyć kilka torów. Sprawdź późny moduł wspólny i brak części.

## B-6713 · Kule do regeneracji · BowlingResurfaceLoad

Spośród zgłoszonych kul mieszczących się w zadanym limicie dotychczasowych regeneracji wybierz do wolnych gniazd najdłużej oczekujące. Wyklucz kule z liczbą zabiegów równą limitowi. Sprawdź remis i brak miejsc.

## B-6714 · Wymiana na trasie · BowlingBackhaul

Na każdym postoju najpierw zdejmij dostawę, potem załaduj zwroty. Wykaż masę i miejsca po każdym postoju albo pierwszy niedozwolony ruch. Sprawdź pełną naczepę przed wymianą i próbę zdjęcia nieobecnej palety.

## B-6715 · Kaucja za stojaki · BowlingRackDeposit

Rozlicz zwroty stojaków po ID według kaucji z chwili wydania. Pokaż kwotę do zwrotu i saldo otwartych wydań. Sprawdź zmianę stawki, ponowne wydanie po zwrocie i zwrot bez wydania.

