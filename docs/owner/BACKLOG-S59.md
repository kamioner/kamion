# S59 · Fala 64 · Nocny rozwóz prasy na Podlasiu

Propozycja dla dyspozytora. Przed wyjazdem wybiera wydanie i podział nakładu. W drodze decyduje, które punkty zdąży obsłużyć przed otwarciem. Po powrocie sprawdza zwroty i koszt kursu.
B-4001–4015 zarezerwował codex-game-triage64-s25. Kolejność jest fabularna. Każdy model bierze własny zestaw danych i sprawdza przewóz palet przez CargoFit.Check z main d17d11918e. Bez zależności między kartami, zmian świata, UI ani zapisu. D102–107 obowiązują. Przykłady to WORKING_VALUE, odbiór Unity zbiorczy.

## B-4001 · Zamknięcie nakładu (NewsprintCutoff)

Dla każdego punktu wybierz ostatnią korektę liczby egzemplarzy z czasem do zamknięcia włącznie. Zero anuluje zamówienie. Podaj sumę i ID spóźnionych korekt. Odrzuć dwa różne stany tego samego punktu w tej samej minucie.

## B-4002 · Wybór mutacji regionalnej (NewsprintEdition)

Dopasuj punkt do wydania według najdłuższego zgodnego prefiksu kodu strefy. Zachowaj zera wiodące. Brak dopasowania wstrzymuje wysyłkę do punktu. Sprzeczne przypisania identycznego prefiksu zgłoś jako błąd.

## B-4003 · Brakujące dodatki (NewsprintInsert)

Dla jednego wydania ustal liczbę kompletnych gazet jako minimum nakładu i ilorazów całkowitych stanów dodatków przez wymagane sztuki na gazetę. Pokaż wszystkie ograniczające dodatki i reszty. Bez wymaganych dodatków dostępny jest cały nakład.

## B-4004 · Podział deficytowego nakładu (NewsprintQuota)

Rozdziel min(zapas, suma zamówień) proporcjonalnie do zamówień metodą największych reszt. Po przydziale całkowitym daj po sztuce według malejącej reszty. Sprawdź remis, zerowy popyt i zachowanie sumy bez przekroczenia zamówień.

## B-4005 · Paczki dla kiosków (NewsprintBundles)

Pakuj osobno dla każdego kiosku. Zwróć liczbę pełnych paczek, rozmiar ostatniej niepełnej i łączną liczbę etykiet po jednej na paczkę. Nie łącz końcówek. Sprawdź pustą dostawę i dokładną wielokrotność pojemności.

## B-4006 · Limit masy palety (NewsprintPalletMass)

Z masy egzemplarza, opaski na paczkę i tary palety oblicz masę brutto w gramach. Podaj najdłuższy początkowy ciąg całych paczek mieszczący się w limicie brutto i ID pierwszej odłożonej paczki. Sprawdź równość limitu i tarę ponad limit.

## B-4007 · Kolejność pod tylnymi drzwiami (NewsprintDoorOrder)

Dla jednej linii palet od drzwi w głąb porównaj kolejność z planem postojów. Wskaż pierwszą paletę zablokowaną przez wcześniejszą w linii paletę na późniejszy postój i ID najbliższej takiej przeszkody. Dopuść kilka palet dla jednego postoju.

## B-4008 · Ostatnia minuta wyjazdu (NewsprintDeparture)

Dla ustalonej trasy wylicz najpóźniejszy start jako minimum terminów ukończenia rozładunku pomniejszonych o skumulowany czas jazdy i obsługi do danego punktu włącznie. Podaj wiążące punkty. Start przed gotowością druku oznacza niewykonalność. Sprawdź przejazd przez północ.

## B-4009 · Przekazanie do busa (NewsprintFeeder)

Dla jednej partii wybierz najwcześniejszy odjazd do wskazanej strefy z miejscem na wszystkie paczki i czasem na przeładunek po przyjeździe ciężarówki. Równość czasu wystarcza. Pokaż różnicę minut do odjazdu po ukończeniu pracy. Sprawdź brak miejsc i remis odjazdów.

## B-4010 · Zamknięty kiosk (NewsprintDropBox)

Przy zamkniętym kiosku sprawdź zgodę na skrytkę, zgodność ID punktu i wolną liczbę miejsc po odjęciu zajętych. Cała partia trafia do skrytki albo wraca do auta z przyczyną odmowy w powyższej kolejności. Sprawdź dokładne wypełnienie i zajętość ponad pojemność.

## B-4011 · Objazd po awarii punktu (NewsprintBypass)

Porównaj plan bazowy z każdym podanym wariantem trasy po zamknięciu jednego punktu. Zsumuj egzemplarze oddane do terminu po doliczeniu jazdy i obsługi. Pominięte punkty dają zero. Wybierz największy wynik, potem najkrótszy czas. Odrzuć powtórzenie punktu w wariancie.

## B-4012 · Dosyłka z rezerwy (NewsprintReserve)

Z jednego zapasu obsłuż całe zgłoszenia braków według rosnącego terminu, pomijając te, do których podana ETA jest po terminie lub zabrakło sztuk. Zwróć przydziały, powody pominięcia i saldo sztuk. Przetestuj mniejsze zgłoszenie po zbyt dużym.

## B-4013 · Zwrot właściwego numeru (NewsprintReturns)

Porównaj zwracane paczki z dostawami po parze punkt i numer wydania. Dla każdej pary sumuj sztuki. Oddziel nieznane pary i wstrzymaj całą grupę przy nadwyżce. W pozostałych podaj przyjęte zwroty i liczbę sztuk pozostających w sprzedaży. Sprawdź dwa numery w jednym kiosku.

## B-4014 · Odbiór makulatury (NewsprintBales)

Z masy przyjętych zwrotów w gramach po odjęciu masy odrzuconych wkładek dla każdej partii policz łączną liczbę pełnych bel o masie z danych i resztę. Porównaj z liczbą miejsc na bele w kursie powrotnym. Zgłoś ujemną masę netto przed sumowaniem.

## B-4015 · Wynik nocnego kursu (NewsprintMargin)

Dla poszczególnych punktów nalicz przewoźne od przyjętych egzemplarzy i opłatę za odebrane paczki zwrotne według stawek w groszach. Odejmij raz koszt paliwa z ml i stałej ceny gr/l, zaokrąglając do grosza od połowy w górę. Pokaż składniki i wynik także przy stracie. Bez księgowania.
