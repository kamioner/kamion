# S56 · Fala 61 · Pralnia i pensjonaty na Podlasiu

Propozycja scenariusza. Przed zmianą turnusu kierowca dostarcza czystą pościel na paletach i zabiera zwroty. Dyspozytor ocenia dostępność kompletów, wykonalność kursu i różnice przy odbiorze.

Każda pozycja jest niezależnym modelem Game.Gameplay z danymi wejściowymi scenariusza i własnym testem EditMode. Wspólny odczyt CargoFit.Check z wymaganiem Pallets jest dostępny na a7e8a8be90. Parametry próbne WORKING_VALUE. D102 bez zmian, D107 przewiduje odbiór Unity po integracji. Podłączenie do rozgrywki pozostaje poza falą.

## B-3701 · Komplety na zmianę turnusu (LinenRoomSets)

Z receptury kompletu i stanu sztuk według rodzaju oblicz liczbę pełnych kompletów do limitu zamówienia i braki do całego zamówienia. Nadmiar poszewek nie zastępuje prześcieradła.

## B-3702 · Podział niedoboru (LinenShortage)

Rozdziel dostępne komplety po jednym na pensjonat w kolejności rosnącego terminu przyjazdu gości, cyklicznie pomijając zaspokojone miejsca. Zwróć przydział i resztę. Sprawdź urwanie ostatniej rundy w połowie.

## B-3703 · Wydanie z pralni (LinenRelease)

Dla danego rozmiaru pobierz wymaganą liczbę sztuk z najwcześniej gotowych partii po kontroli, dopuszczając podział. Zwróć pobrania lub niedobór bez wydania. Partia gotowa dokładnie przy odjeździe liczy się.

## B-3704 · Pełne paczki (LinenBundleMix)

Znajdź dokładne pokrycie zamówienia z ograniczonych zapasów zamkniętych paczek różnych wielkości. Minimalizuj liczbę paczek, potem leksykograficznie listę ID rodzajów. Sprawdź przypadek, w którym największa paczka uniemożliwia rozwiązanie.

## B-3705 · Formowanie palet (LinenPalletBuild)

Układaj paczki kolejno na aktualnej palecie do limitu masy brutto z tarą lub wysokości stosu z podstawą. Zwróć skład palet, odrzuć pojedynczą za dużą paczkę. Dokładne osiągnięcie obu limitów jest poprawne.

## B-3706 · Kolejność rozładunku (LinenDoorAccess)

Dla rzędu palet od drzwi i listy postojów policz obce palety wymagające czasowego wyjęcia przed ostatnią paletą każdego odbiorcy. Po postoju przywróć ich kolejność. Jedna przeszkoda przed dwiema paletami klienta liczy się raz na postój.

## B-3707 · Wymiana na trasie (LinenBaySwap)

Symuluj wydanie czystych i odbiór zwrotów na każdym postoju w osobnych przedziałach o stałej pojemności w paletach. Zwróć stany lub pierwszy niewykonalny postój. Wolne miejsce po czystych nie zwiększa limitu zwrotów.

## B-3708 · Dostęp do rampy (LinenDockSlot)

Znajdź najwcześniejszy ciągły wolny przedział obsługi po przyjeździe w godzinach pracy obiektu. Uwzględnij nakładające się rezerwacje i czas obsługi z danych. Koniec obsługi równy zamknięciu jest dopuszczalny.

## B-3709 · Spóźniona partia (LinenLastDeparture)

Wylicz najpóźniejszy wyjazd z pralni dla ustalonej trasy z czasami przejazdu, obsługi i oknami zakończenia dostaw. Dopuść czekanie przed otwarciem. Podaj zapas względem gotowości towaru. Sprawdź wcześniejszy postój ograniczający całą trasę.

## B-3710 · Potwierdzenie odbioru (LinenScanMatch)

Porównaj manifest paczek dla obiektu ze skanami. Zwróć oddzielnie brakujące, obce i powtórzone ID oraz liczbę unikalnych zgodnych. Dwukrotny skan obcej paczki trafia do obu odpowiednich zestawów.

## B-3711 · Uszkodzona plomba (LinenSealHold)

Porównaj oczekiwane i odczytane plomby palet. Brak odczytu lub niezgodność wstrzymuje całą paletę. Zwróć sztuki przyjęte i wstrzymane według rodzaju. Dwie palety z tym samym odczytem wstrzymaj obie.

## B-3712 · Ważenie zwrotów (LinenReturnScale)

Dla każdej palety odejmij tarę i porównaj netto z sumą mas nominalnych zwracanych sztuk. Zwróć odchylenie ze znakiem i listę przekroczeń tolerancji w gramach. Równość mieści się w tolerancji, brutto poniżej tary jest błędem.

## B-3713 · Obieg u klienta (LinenClientStock)

Odtwórz stan sztuk według obiektu i rodzaju ze stanu otwarcia, przyjęć i zwrotów w kolejności dziennika. Wskaż pierwszy zwrot ponad stan. Późniejsze wydanie ani zapas innego obiektu nie pokrywają wcześniejszego braku.

## B-3714 · Powrót do sortowni (LinenSortDeadline)

Z terminów odbioru, czasu powrotu do bazy i rozładunku wyznacz pierwszą dostępną sesję sortowania dla każdej partii. Sesje mają granicę przyjęcia włącznie i brak limitu miejsc. Sprawdź przejście przez północ i brak kolejnej sesji.

## B-3715 · Rozliczenie usługi (LinenServiceQuote)

Wyceń przyjęte sztuki według cennika rodzaju w groszach, dodając opłatę za postój raz na obsłużony postój z dodatnim przyjęciem. Pokaż rozbicie i sumę bez księgowania. Wstrzymane sztuki pomiń, brak stawki dla przyjętych blokuje wycenę.

