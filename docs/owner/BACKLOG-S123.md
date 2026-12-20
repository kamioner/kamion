# S123 · Fala 128 · Turniej petanki na Podlasiu

Propozycja. Gracz kompletuje palety ze stalowymi bulami, świnkami, taśmami granicznymi, workami żwiru, belkami torowymi, grabiami, tabliczkami wyników i namiotami cieniowymi dla parkowego bulodromu na Podlasiu, planuje rozładunek oraz rozlicza kaucje i dobę turnieju. Każdy model działa niezależnie na jawnych danych scenariusza; integracja z grą wymaga osobnego odbioru.

Czysty C# w `Game.Gameplay`, typy pomocnicze zagnieżdżone. Jedyna zależność poza biblioteką standardową to `game/Assets/_Project/Gameplay/CargoFit.cs` (tylko odczyt). Przed obliczeniem dla kursu paletowego wywołaj `CargoFit.Check(CargoFit.Feature.Pallets, declared)`. Przy `Unknown` lub `Incompatible` zwróć werdykt bez wyniku. Nie zmieniaj wejścia. Rozróżnij błędne dane i niewykonalność. Sprawdź identyfikatory, odwołania, zakresy i przepełnienia. Zachowaj kolejność zdarzeń, pozostałe remisy rozstrzygaj po ID ordinal. Stosuj mm, g, grosze i ciągłe całkowite minuty symulacji z oknami `[od, do)`. Parametry fikcyjnego scenariusza z danych, przykłady `WORKING_VALUE`.

D102: waluta PLN (grosze), stała cena paliwa z pliku ustawień, nowe oferty stałego klienta po 3 udanych (opłaconych) dostawach, jedna firma na profil, raport dnia o północy symulacji. Bez zmian UI, skórek, ruchu AI, scen, świata, KTL, kierownic i zapisu gry. D107: testy i kompilacja offline w kartach, zbiorczy odbiór Unity po fali.

## B-10401 · Bule według średnicy i masy · PetanqueBouleSpecMatch

Dla każdego boiska odfiltruj nieuszkodzone bule, których średnica w mm oraz masa w g mieszczą się w domkniętych przedziałach `[min, max]` z danych scenariusza. Pokryj zapotrzebowanie sprawnymi sztukami i wypisz ID odrzucone jako uszkodzone albo poza zakresem średnicy lub masy. Wartość równa granicy jest dopuszczalna. Próba graniczna — Bula dokładnie na górnej granicy masy pokrywa zapotrzebowanie.

## B-10402 · Zestawy bule i świnka · PetanqueJackSets

Według kodu średnicy i typu powierzchni zestaw komplety złożone z 3 pasujących bul oraz 1 drewnianej świnki tej samej klasy z danych. Podaj maksimum pełnych zestawów oraz reszty bul i świnek każdego kodu. Nie łącz sztuk o różnych kodach ani klasach nawet przy braku jednej sztuki. Próba graniczna — Trzy zgodne bule gotowe, ale brakuje pasującej świnki.

## B-10403 · Cięcie taśm granicznych boisk · PetanqueBorderTapeCut

Z każdej rolki taśmy granicznej boiska po odjęciu uszkodzonych końców policz pełne odcinki o zadanej długości z zapasem na cięcie wyłącznie między odcinkami. Zwróć łączną liczbę odcinków i braki do zamówienia. Próba graniczna — Ostatni odcinek kończy się dokładnie na krawędzi rolki.

## B-10404 · Worki żwiru według frakcji · PetanqueGravelLotOrder

Każdemu boisku w kolejności zgłoszeń wydaj worki żwiru z jednej najmniejszej wystarczającej partii o wymaganej frakcji i wilgotności z danych. Zwróć numery przydzielonych partii oraz listę niespełnionych zgłoszeń. Próba graniczna — Nieudany przydział pozostawia pełny stan partii dla kolejnego boiska.

## B-10405 · Belki ograniczające tor · PetanqueLaneSpanFit

Przydziel regulowane belki ograniczające o domkniętych przedziałach dopuszczalnej długości do boisk posortowanych rosnąco po długości. Wybieraj wolną pasującą belkę z najniższym górnym limitem. Wypisz pary i braki. Próba graniczna — Dłuższe boisko wymaga jedynej uniwersalnej belki.

## B-10406 · Grabie na przerwy między rundami · PetanqueRakePeak

Z harmonogramu przerw oblicz szczyt równoczesnych wypożyczeń grabi dla każdej klasy szerokości oraz dodatkowy zapas do dowozu ponad stan bulodromu. Zwrot i wydanie w tej samej minucie księguj najpierw jako zwrot. Próba graniczna — Zwrot i wydanie w tej samej minucie.

## B-10407 · Tabliczki wyników w gniazdach palety · PetanqueScoreSlotPack

Sprawdź podany przydział tabliczek wyników i kasetek z kredą do gniazd palety według długości, grubości i łącznej masy z tarą opakowania. Zwróć wszystkie naruszenia wraz z identyfikatorami. Próba graniczna — Każda tabliczka pasuje wymiarami, ale tara przekracza limit masy.

## B-10408 · Palety namiotów cieniowych do windy · PetanqueCanopyLiftBatches

Podziel kolejkę palet ze złożonymi namiotami cieniowymi na maksymalne kolejne partie do windy według masy i liczby miejsc. Wskaż pierwszą paletę niemożliwą do załadunku. Próba graniczna — Pojedyncza paleta przekracza limit pustej windy.

## B-10409 · Wybór rampy bulodromu · PetanqueClubDockSlot

Dla czasu przyjazdu i czasu obsługi znajdź najwcześniejszą wolną lukę w godzinach pracy każdej rampy po odjęciu rezerwacji. Zwróć najlepszą rampę i czas oczekiwania albo odmowę. Styk z rezerwacją jest dozwolony. Próba graniczna — Obsługa kończy się dokładnie przy początku rezerwacji.

## B-10410 · Otwarcie boiska do gry · PetanqueLaneRelease

Dla każdego boiska wyznacz pierwszą minutę dostępności wszystkich wymaganych kategorii sprzętu po odbiorach częściowych. Dla niegotowych boisk wypisz brakujące kategorie. Próba graniczna — Ostatnia dostawa domyka dwie kategorie jednocześnie.

## B-10411 · Dostęp do palet od tyłu naczepy · PetanqueRearUnload

Dla niezależnych rzędów liczonych od drzwi naczepy i kolejności postojów wskaż na każdym postoju palety, które trzeba chwilowo wyjąć, aby dostać się do dostawy. Usuń dostarczone i odtwórz kolejność reszty. Wspólną przeszkodę licz raz na postój. Próba graniczna — Dwie dostawy na jednym postoju dzielą tę samą paletę zasłaniającą.

## B-10412 · Objazd po zapasowe bule · PetanqueSpareBoules

Porównaj warianty objazdu przez magazyny mające wymaganą specyfikację bul. Uwzględnij oba odcinki drogi, godziny otwarcia i czas wydania. Spośród powrotów w terminie wybierz najkrótszy dystans, potem najwcześniejszy powrót. Odróżnij brak zapasu od spóźnienia. Próba graniczna — Magazyn z zapasem otwiera się za późno na powrót w terminie.

## B-10413 · Piecza nad stoperami i przymiarami · PetanqueTimerCustody

Odtwórz położenie każdego stopera i przymiaru odległości z manifestu początkowego oraz przekazań między autem, boiskami i bazą. Przy niezgodnym nadawcy zwróć indeks pierwszego błędu i ostatni poprawny stan. Zdarzenia w tej samej minucie rozstrzygaj kolejnością wejścia. Próba graniczna — Przekazanie z boiska, które nie ma danego przedmiotu.

## B-10414 · Kaucje za komplety turniejowe · PetanqueLoanSetBond

Dla wydanych kompletów turniejowych i zwrotów do chwili rozliczenia policz zwolnioną i zatrzymaną kaucję według kwot z manifestu. Zwrot dokładnie w chwili rozliczenia uwzględnij, ponowny zwrot odrzuć. Sprawdź zachowanie sumy. Potrącenie ogranicz do kaucji. Próba graniczna — Koszt naprawy przewyższa kaucję jednego kompletu.

## B-10415 · Raport dobowy turnieju · PetanqueMidnightLedger

Pogrupuj opłacone kursy turnieju według boiska i doby płatności. Zwróć liczbę kursów, przychód, koszty przypisane do tych kursów i saldo. Pomiń nieopłacone. Płatność dokładnie o północy trafia do kolejnej doby. Próba graniczna — Płatność dokładnie o północy należy do kolejnej doby.
