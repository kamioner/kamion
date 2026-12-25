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
