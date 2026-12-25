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
