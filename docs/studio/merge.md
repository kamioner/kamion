# Integracja rundy 2 · 26.12.2026

Na `studio-runda2` połączono `studio-integ` (`4aad859d9f`), `studio-jazda` (`56f5212836`) i `studio-swiat` (`0bc05ccac5`). Poniższe ustalenia zastępują wcześniejsze propozycje połączenia działów.

## Co powstało

- Przy rampie działa jeden licznik `DockTries`. Podpowiedzi czytają z niego przebieg cofania. Po powrocie na start uwzględniają postojowy i bieg D. Krótkie poprawki i ponowne kliknięcie bez cofania nie zwiększają liczby prób. Po dwóch nieudanych próbach można oddać zestaw placowemu. Rozładunek potwierdza gracz.
- Wynik z `DockManoeuvre.Last` trafia na bieżącą wypłatę tylko dla tej samej dostawy. Placowy nie zmienia kwoty. Nie ma premii za manewr. Format zapisu bez zmian, próby i wynik nie są utrwalane.
- Przy konflikcie w `DeliveryDockAdapter` zachowano ostrzeżenie o złym kierunku naczepy przed podpowiedzią cofania. Pasek nie pokazuje godziny ani drugiego pomiaru przy kamerze. W `DrivingLabBootstrap` pozostały śledzenie naczepy przez streamer, uruchomienie ruchu i obsługa Esc przy rampie.
- Z ekranu jazdy PC zniknął przycisk klaksonu. Zostają klawisz K i wciśnięcie prawego drążka oraz zmiana przypisań.
- Karta kursu 10,1 km pokazuje około 18 min. Szacunek to czas GPS × 1,5 plus 3 min na placu (`WORKING_VALUE`, jeden pomiar producenta). Stałe oferty korzystają z mapy i czasu pełnej trasy bazowej. Test sprawdza przebieg obu tras przy 40 t.
- „Przejmij zestaw” ma start i odbiór w punkcie (773333,1 m, 586126,1 m), kierunek 41,3°, kafel `dw678-03`. Planer wyznaczył 5729 m do celu. Wpis pozostaje wyłączony (`enabled: false`), pierwszy kurs to nadal `etap2-powrot`. KTL pozostaje wyłączony.

## Kontrola offline

Roslyn i biblioteki Unity 6000.3.28f1, 1352 pliki C# łącznie z edytorem i testami. W 13 projektach `dotnet test -c Release` przeszło 1148 z 1149 testów. Jedyny wyjątek to `NavVoicePackTests.RuntimeKeysMatchManifestAndWavSignatures` z powodu wskaźnika Git LFS zamiast WAV. Powtórka nawigacji bez tego testu dała 278/278. Przeszły też programy kontrolne zegara, wycieraczek i chmur. Wszystkie 18 nowych plików w Assets ma własne, unikalne GUID-y.

## Do obejrzenia w grze · UNVERIFIED

1. Sprawdzić nowy profil, Enter i pad od menu do wypłaty, potem powrót do menu po jeździe. Wczytać stary zapis w trasie i przy rampie. Wykluczyć drugą wypłatę oraz przeniesienie wyniku między kursami.
2. Przejść [11 punktów jazdy](jazda.md#co-obejrzeć-w-grze-wszystko-unverified) i `DockHelpTests`. Sprawdzić shader w playerze, obrys w słońcu i nocą, lusterka, tor naczepy, próbę w złym kierunku, powtórkę bez podskoku i placowego przy płocie magazynu. Upewnić się, że podpowiedzi nie nakładają się, a klakson działa bez przycisku na ekranie.
3. Przejść [listę świata](swiat.md#co-obejrzeć-i-zmierzyć-w-grze) i `RoadTrafficTests`. Porównać klatki i GC przy `-traffic 0` i `-traffic 1`. Obejrzeć pojawianie się aut, asfalt pod wiaduktem 3,2 km przed celem, kolizję i granice kafli. Sprawdzić widoczność nieruchomych kół i braku świateł z kabiny. Bez wymuszenia ruchu sprawdzić zapis i przywracanie ustawień.
4. Przed włączeniem krótkiego kursu sprawdzić, czy zestaw stoi na prawym pasie na asfalcie, nie blokuje przejazdu i auta go omijają. Zmierzyć przejazd do wypłaty (cel 10–15 min). Po skróceniu trasy potrzebna będzie jej własna mapa na karcie.

# Integracja rundy 3 · 26.12.2026

Na `studio-runda3` od `studio-runda2` połączono kolejno `main` (8f95e6a0ad), `studio-integ` (bbcc7f0865), silnik (f556e74add), jazdę (3de558ebb9), karierę (2e571b5f5c), interfejs (965d64d8c4) i świat (05fc4811d7). Pochodzenie wszystkich gałęzi i `codex-integ-gra-s25` potwierdzono przez `git merge-base --is-ancestor`. HANDOVER i PLAN są identyczne z main. KTL i „Przejmij zestaw” pozostają wyłączone.

## Rozładunek i wypłata

- Gracz potwierdza rozładunek. Gra zapisuje położenie przy rampie, księguje wypłatę pod identyfikatorem dostawy i odczytuje kwotę. Po zwolnieniu ładunku sprawdza wpis przed pokazem. Przy błędzie odczytu pozwala ponowić próbę. O stanie wypłaty rozstrzyga księga, także po przerwaniu gry.
- Ujęcie rampy trwa 3,5 s, po nim widać do 50 m śladu naczepy przez 5 s. Krótszy niż 0,5 m ślad jest pomijany. Pominięcie prowadzi do wypłaty. Ten sam klawisz nie wybiera oferty ani nie otwiera pauzy. Wznowienie opłaconego kursu omija pokaz.
- Gra szuka kolejnego kursu przed pierwszym wyświetleniem karty. Jeśli po wczytaniu brakuje pozycji lub oferty, ponawia wyszukiwanie na otwartej karcie. Po dwóch opłaconych kursach w tym samym kierunku można jechać z pamięci za dodatkowe 30 zł. Powrót do GPS odbiera tylko tę premię. Księga czyta wersje 1–3 oraz wersję 4 z premią.

## Jedna wskazówka

- Na placu prowadzi pasek cofania. Nauka podmienia jego treść. Mapa zachowuje flagę, głos i baner GPS ustępują. Gotowy zestaw dostaje przycisk potwierdzenia. Przy oczekiwaniu na rozładunek gra korzysta z zapamiętanego identyfikatora naczepy.
- W trasie zapowiedź głosowa i bliski skręt mają pierwszeństwo przed poradą o jeździe. Próg roboczy to większa z odległości 50 m i drogi pokonywanej przez 5 s. Podczas nauki znikają strzałki i pasek pasów. Dyspozytor może zastąpić odległy skręt, gdy nauka i GPS milczą. Na kursie z pamięci dyspozytor nie zużywa wskazówek. Pomoc na placu pozostaje dostępna.
- Pauza korzysta z obsługi zapisu silnika. Przy błędzie wyjścia gracz może ponowić zapis. Czas ostatniego zapisu dotyczy bieżącej dostawy.

## Sprawdzone offline

Roslyn z bibliotekami Unity 6000.3.28f1 skompilował 1364 pliki C# gry, edytora i testów, również z symbolami Windows. Osobno przeszedł Game.Gameplay z UNITY_STANDALONE_WIN bez UNITY_EDITOR. W 13 projektach `dotnet test -c Release` przeszło 1237/1237 bez pominięć. W tym 147 testów pętli kursu, 35 nauki, 47 rampy i 281 nawigacji. Test WAV potwierdził nagłówki i SHA-256 wszystkich 100 nagrań z głównego repozytorium względem manifestu tej gałęzi. Przeszły kontrole zegara, wycieraczek i chmur. Wszystkie 13 nowych plików w Assets ma własne .meta z unikalnym GUID. Wyniki i logi są w `artifacts/studio/fala6/merge3` głównego repozytorium.

## Odbiór w grze · UNVERIFIED

1. W obu skórkach przejechać od menu przez dwie wypłaty. Obejrzeć podpowiedzi przy ruszaniu, skręcie, na DW678 od 3,4 do 1,9 km przed celem i na placu. Sprawdzić jednocześnie minimapę, ekran kabiny i głos. Powtórzyć bez GPS.
2. Przy rampie sprawdzić powtórkę, placowego i ręczne potwierdzenie. Obejrzeć oba ujęcia i pominąć każde z osobna klawiaturą i padem. Sprawdzić pierwszą klatkę karty oraz wybór zwykłej oferty i kursu z pamięci.
3. Na kopii profilu wczytać stary zapis w trasie i przy rampie. Przerwać grę podczas każdego ujęcia. Sprawdzić pojedynczą wypłatę, premię, paliwo, pustą naczepę i możliwość przyjęcia następnego kursu. Sprawdzić pauzę, zablokowany zapis, ponowienie i wyjście do menu.
4. Uruchomić PlayMode, zwłaszcza `Wave16RampSettlementTests` i `NavTripTests`. Zmierzyć GC podczas jazdy i oczekiwania na potwierdzenie. Obejrzeć światła i posłuchać mijania aut. Koła aut w ruchu nadal są częścią siatki nadwozia i nie obracają się.

## Fala 6 · poprawki po sześciu recenzjach · 26.12.2026

Na `studio-runda3` połączono lokalny `studio-integ` do `fb6ca74b44`. Z 27 łatek po usunięciu powtórzeń zostały 22 poprawki. Cztery kolejne wynikają ze sprawdzenia hipotez w kodzie i próbach offline. Każda poprawka ma osobny commit. Tabela decyzji i logi są w `artifacts/studio/fala6/popraw/` głównego repozytorium. KTL pozostał wyłączony.

### Co powstało

- Menu pomija uszkodzoną nieaktywną firmę i zgłasza problem. Odczytuje każdą historię raz dla listy i salda. Przy uszkodzeniu aktywnej firmy nadal umożliwia ponowienie. Po przerwaniu pierwszego przyjęcia lub porzuceniu wraca pierwsza karta. Można wznowić objazd przez dostępny odcinek bez własnego startu. Po odświeżeniu ofert zatwierdzenie wybiera widoczną pracę.
- Po przerwanym przyjęciu powrotu gra rozpoznaje zweryfikowaną kopię i kwit poprzedniej wypłaty. Błąd zakupu paliwa pozwala ponowić rozliczenie. W próbie z 4,2 l po 6,50 zł został jeden paragon i 218,70 zł z 246 zł. Automatyczne ponowienie zapisu czeka do wznowienia jazdy.
- Pierwszy Enter przy rampie potwierdza rozładunek. Przypisania N i Enter do jazdy chronią premię przed włączeniem GPS lub mapy. Przyciski pada na karcie wypłaty nie wysyłają poleceń do skrzyni, postojowego ani kierunkowskazów. Po zmianie przypisania odświeża się skrót rozładunku. W ustawieniach po powrocie z jazdy jest przycisk kierownicy. Zamknięcie panelu zwalnia poprzednie menu.
- Przy cofaniu najpierw zwalniamy postojowy. Powrót na początek manewru zachowuje pomoc. Po wyjechaniu dalej niż 150 m od rampy GPS odzyskuje pierwszeństwo (WORKING_VALUE). Po wczytaniu wynik podaje pomiar bez zgadywania liczby prób. Podpowiedź nie zakłada koloru trasy, a niewidoczna lekcja łuku czeka na kolejny skręt. Wypłata i wskazówka dojazdu do odbioru mają pierwszeństwo przed poradnikiem.
- Auta z przeciwka po minięciu opuszczają symulację poza widokiem. Modele odświeżają się po zmianie gotowych kafli. Obsługa rampy i nauki powstaje razem z zestawem bez wyszukiwania go przy każdej dołączonej scenie. Napisy odliczania do startu cofania są przygotowane z góry.

### Weryfikacja offline

Roslyn z Unity 6000.3.28f1 skompilował 1364 pliki oraz osobno Game.Gameplay dla Windows bez UNITY_EDITOR. W 13 projektach `dotnet test -c Release` przeszło 1258/1258 testów. Dodatkowo przeszło 21 prób .NET z zastępnikami sceny, 170 scenariuszy fizyki (1057 kontroli), 36 tras nawigacji, zegar, wycieraczki i chmury. Test głosu użył lokalnych nagrań z głównego repozytorium wyłącznie w katalogu wyjściowym testu.

W próbach .NET odliczanie 39–6 m zeszło z 3536 B do 0 B, a 240 klatek przy stałych modelach z 6528 B do 0 B. Dwie historie po 2048 wpisów z punktem wznowienia wymagały około 2,18 MB zamiast 4,26 MB. Nowy prototyp auta wciąż wymaga przygotowania zasobów.

### Do obejrzenia w grze · UNVERIFIED

1. Na kopii starej i nowej firmy sprawdzić wznowienie na drodze, po odpięciu naczepy, na objeździe i przy rampie. Powtórzyć przerwanie pierwszego przyjęcia i powrotu, uszkodzenie pliku głównego przy sprawnej kopii, blokadę zapisu paliwa, ponowienie oraz wyjście z pauzy. Sprawdzić jeden kwit, paragon i saldo. Format zapisów bez zmian. Sam punkt v1 bez warunków odczytuje Restore, ale wznowienie w scenie wymaga zapisanych warunków. Przerwanie między wypłatą a tankowaniem może pozostawić samą wypłatę.
2. Przejechać dwa kursy w obu skórkach. Zmierzyć czas do pierwszej wypłaty, sprawdzić wybór pracy po wyszukaniu i możliwość fizycznego podjazdu po powrót. Na kursie z pamięci porównać zwykłe skróty z przypisaniami N i Enter do jazdy. Sprawdzić premię po wczytaniu, głośny manewr, napis przy łuku i skrót nazwy alei Paderewskiego.
3. Minąć bramę, po 260 m ustawić nowy cel, sprawdzić głos i oba ekrany GPS. Wrócić na plac. Dwa razy ponowić cofanie, użyć placowego, zapisać i wznowić. Obejrzeć ocenę, kamery, ślad i pomijanie pokazu. Zmienić Y na RB, odłączyć pad, potwierdzić pierwszym Enterem. Na wypłacie sprawdzić A i krzyżak, lampkę postojowego oraz kierunkowskazy.
4. Uruchomić EditMode i PlayMode, zwłaszcza NavTripTests, Petla06ReceiptTests i RoadTrafficTests. Przejechać granicę kafli w obu kierunkach. Porównać GC.Alloc i czas klatki z ruchem i bez, obejrzeć lusterka przy spojrzeniu w tył, światła i zmianę szczegółowości, sprawdzić zwolnienie siatek oraz powrót z ustawień kierownicy.

# Integracja rundy 4 · 26.12.2026

Gałąź `studio-runda4` powstała z `studio-integ3` (9c0faec349). Dołączono kolejno `main` (4c32533a1b), `studio-g-interfejs` (836930db5f) i `studio-g-jazda` (fa589f40a2). Git połączył tekst bez konfliktów. Wspólne ekrany zachowują przesunięcie podkładu mapy po zmianie kafla, czas przyjazdu przy rampie i obsługę zamykania wypłaty, a także nowe zegary, trzy stany GPS, zysk, kamerę i instruktora. Start przy Mazowieckiej bez zmian. KTL pozostaje wyłączony.

## Co się zmieniło po odbiorze

- W obu skórkach panel pauzy i lista klawiszy mają pełne krycie. Wokół nich nadal widać przyciemnioną grę.
- Gdy można poprowadzić do załadunku, karta z „Prowadź” zastępuje pustą listę wraz z komunikatem o placu i przyciskiem powrotu. Na pozostałych listach przycisk „Plan pracy” otwiera plan pracy. Gdy nie ma dokąd prowadzić, pozostaje informacja o przyczynie.
- Pierwszeństwo ma cofanie. W trasie prowadzi GPS podczas zapowiedzi głosowej, przygotowania i wykonania manewru oraz ostrzeżeń. Przy odległym manewrze może odezwać się dyspozytor, potem nauka pierwszego kursu. Podczas pauzy czas wskazówki stoi. Kurs z pamięci nie zużywa wskazówek.
- Dyspozytor podaje czynność. [Pomiary DW678](swiat.md#runda-4--dyspozytor-na-dw678) obejmują trzy warianty powrotu. Minimapę zabezpieczono przed znikaniem liter przy łamaniu dłuższego napisu na dwa wiersze.

## Sprawdzone poza grą

Roslyn z bibliotekami Unity 6000.3.28f1 skompilował 1365 plików C# gry, edytora i testów oraz osobno Game.Gameplay dla Windows bez UNITY_EDITOR. W 13 projektach `dotnet test -c Release` przeszło 1286/1286 bez pominięć, w tym odczyt dawnych ksiąg, profilu i kursu bez pola wskazówek. Format zapisów bez zmian. Test WAV potwierdził nagłówki RIFF/WAVE i SHA-256 dla 100 nagrań z głównego repozytorium skopiowanych do katalogu wyjściowego testu. Nowy ReverseCoach.cs ma własny plik .meta z unikalnym GUID.

Przeszły też 36 tras wzorcowych, 170 scenariuszy fizyki (1057 kontroli), zegar, wycieraczki i chmury. Pomiar .NET dla 6000 kroków dyspozytora dał 0 B. Kierowca wykonujący tylko polecenia instruktora zaliczył 300/300 manewrów przy małych odchyleniach i 196/300 w szerszej serii. W 102 próbach z tej drugiej grupy instruktor zamilkł. [Model kinematyczny i zakresy startu](jazda.md) pomijają kolizje. Logi, trasy i TRX są w `artifacts/studio/fala8/` głównego repozytorium.

## Odbiór w grze · UNVERIFIED

1. W obu skórkach zatrzymać grę przy widocznym „450 m”. Sprawdzić panel, klawisze, powrót z ustawień i wznowienie. W PlayMode uruchomić MainMenuScreenTests.
2. Przejechać z Mazowieckiej do Wiaduktu. Na DW678 porównać obie mapy, głos, napisy i rzeczywiste miejsca. Sprawdzić objazd, wznowienie ze starego zapisu i kurs z pamięci. Uruchomić NavTripTests i NavHudTests, zmierzyć GC.Alloc podczas zmiany napisów.
3. Na obu rampach cofać tylko według instruktora. Sprawdzić ciszę przy dużym odchyleniu, próbę od nowa, przeszkody, lusterka, znikanie GPS i powrót do potwierdzenia rozładunku. Wczytać stary zapis przy rampie i sprawdzić jedną wypłatę.
4. Po wypłacie sprawdzić zysk i otworzyć zlecenia poza placem. Enter i A mają wybrać „Prowadź” i ustawić dojazd do wskazanego załadunku. Sprawdzić też brak pobliskiej oferty oraz „Plan pracy”. Uruchomić Petla03Tests i Petla06ReceiptTests.
