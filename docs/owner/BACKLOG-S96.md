# S96 · Fala 101 · Przewóz stłuczki szklanej między punktami zbiórki i sortowniami Podlasia

Propozycja. Każdy model jest samodzielny. MODEL oznacza nazwę z nagłówka. Integracja z grą wymaga osobnego zadania.

Model Game.Gameplay.MODEL w czystym C# z typami zagnieżdżonymi. Dla kursu luzem najpierw CargoFit.Check(CargoFit.Feature.LooseBulk, declared). Przy Unknown i Incompatible zwróć werdykt bez wyniku. Poza CargoFit tylko biblioteka standardowa. Wszystkie dane przekazuje wywołujący. Bez mutacji wejść. Rozróżnij błędne dane i niewykonalność. Sprawdź ID, duplikaty definicji, zakresy i przepełnienia. Zachowaj kolejność zdarzeń, remisy po ID ordinal. Jednostki to mm, g, grosze i ciągłe minuty symulacji, przedziały [od, do). Parametry z danych, przykłady WORKING_VALUE.

D102 obowiązuje w całej fali. PLN, stała cena paliwa z danych, nowe oferty stałego klienta po 3 udanych opłaconych dostawach, jedna firma na profil i raport o północy symulacji. Bez zapisu gry, UI, AI, świata, KTL, kierownic i migracji. D107 wymaga testów offline i przygotowania NUnit EditMode do zbiorczego odbioru.

## B-7701 · Kolor zasypu · CulletColor

Z listy pełnych pojemników w kolejności trasy pobierz najdłuższy prefiks zgodny z macierzą dozwolonych domieszek koloru docelowego i limitem masy. Podaj masę i pierwszy powód zatrzymania. Sprawdź równy limit i zakaz pominięcia obcego koloru.

## B-7702 · Dwie komory wywrotki · CulletPartition

Przypisz dwa różne kolory do dwóch komór o podanych pojemnościach w g. Bez mieszania wybierz ustawienie maksymalizujące zabraną masę przy częściowym poborze. Zwróć reszty. Sprawdź remis i konieczność zamiany komór.

## B-7703 · Odzysk metalu · CulletMagnet

Dla kolejnych partii z podaną masą metalu symuluj separator o wspólnej pojemności. Zwróć masę po oczyszczeniu i pozostały metal każdej partii. Sprawdź wyczerpanie w połowie partii i bilans całego kursu.

## B-7704 · Próbki z ceramiką · CulletCeramic

Połącz rozłączne próbki z jednej dostawy przez sumę mas ceramiki i sumę mas próbek. Odrzuć dostawę powyżej limitu ppm bez zaokrąglania. Sprawdź nierówne próbki, równość i brak pomiaru.

## B-7705 · Frakcja sitowa · CulletScreen

Podziel masy ziaren według rozmiaru w µm na podziarno, odbiór i nadziarno. Obie granice odbioru włącznie. Sprawdź masy na progach, odwrócone progi i zachowanie sumy.

## B-7706 · Rozliczenie suchej masy · CulletMoisture

Dla partii z wilgotnością w promilach oblicz łączną suchą masę w g, odrzucając ułamek dopiero po sumowaniu. Podaj niedobór do kontraktu. Sprawdź sumę ułamków i skrajne wilgotności.

## B-7707 · Opróżnianie leja · CulletHopper

Wyznacz najwcześniejszą pełną minutę zrzutu całej dostawy do leja o stałym odpływie g/min od przyjazdu. Odpływ ustaje przy zerze. Sprawdź brak odpływu, ładunek większy niż lej i ostatnią minutę okna.

## B-7708 · Postoje kruszarki · CulletCrusher

Oblicz koniec przetwarzania masy od startu przy stałej wydajności g/min z pominięciem sumy przedziałów postojów. Ostatnią minutę zaokrąglij w górę. Sprawdź nakładanie postojów i koniec dokładnie przed postojem.

## B-7709 · Wybór boksu · CulletBay

Wybierz boks pusty lub z tym samym kolorem mieszczący cały zrzut. Najpierw oszczędzaj puste boksy, następnie minimalizuj wolną masę po zrzucie. Sprawdź idealne dopasowanie i brak pojedynczego boksu.

## B-7710 · Pozostałość po poprzednim kursie · CulletResidue

Dla znanej masy resztek obcego szkła i nowego zasypu wyznacz minimalną całkowitą masę resztek do usunięcia w g, aby udział w końcowej mieszance nie przekraczał limitu ppm. Sprawdź zerową tolerancję i wynik o gram mniejszy.

## B-7711 · Pochodzenie stłuczki · CulletTrace

Rozlicz pobrania FIFO z kolejnych dosypów do magazynu. Podaj dla każdego kursu masy z partii źródłowych i saldo. Przy niedoborze odrzuć całe pobranie. Sprawdź pobranie na styku partii i ponowne pobranie po odmowie.

## B-7712 · Wstrzymanie partii · CulletRecall

Z wykazu udziałów partii w kursach i listy wycofanych partii zwróć kursy do wstrzymania, masę skażoną i całą zatrzymaną masę. Sprawdź dwa trafienia w jednym kursie, brak trafień i zdublowaną parę partia–kurs.

## B-7713 · Premia za czystość · CulletPremium

Z dostarczonych progów maksymalnej zawartości zanieczyszczeń w ppm wybierz najmniejszy spełniony próg i nalicz premię w groszach za tonę proporcjonalnie do masy, w dół do grosza. Sprawdź nieposortowane progi, równość i brak premii.

## B-7714 · Odmowa sortowni · CulletRedirect

Po odmowie wybierz alternatywną sortownię przyjmującą kolor i masę, z czasem na dojazd, oczekiwanie i rozładunek w oknie. Maksymalizuj podaną wypłatę pomniejszoną o koszt objazdu w groszach. Sprawdź ujemny wynik i remis rozstrzygany wcześniejszym końcem.

## B-7715 · Bilans sortowni o północy · CulletBalance

Dla wskazanego dnia symulacji i salda otwarcia uzgodnij przyjęcia, odrzuty i wydania z pomiarem zamknięcia dla każdego koloru. Zwróć różnicę pomiar minus oczekiwane saldo. Sprawdź ruch dokładnie o północy i chwilowy ujemny stan.
