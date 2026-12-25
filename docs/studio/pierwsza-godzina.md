# Dział: pierwsza-godzina

Podstawa: zrzuty `menu.jpg`, `card.jpg`, `hud.jpg`, `kurs.jpg` (25.12.2026, build #13) i kod. Dział nie uruchamiał gry. Zachowanie graczy to hipoteza, dopóki ktoś nowy nie zagra.

## Diagnoza: minuta po minucie

| Kiedy | Co widzi nowy gracz | Gdzie się poddaje |
|---|---|---|
| 0:00 | „Jazda testowa”, zaznaczony „Plac testowy”, „Etap 2 · DW678”, „1/13”. | Nic nie mówi, co jest grą. Enter prowadzi na pusty plac bez zleceń. **Pierwsze miejsce rezygnacji.** |
| 0:30 | Kabina, czerwone „POSTOJOWY”, GPS do Tykocina, którego gracz nie wybierał. | Gaz nie działa. Podpowiedzi „Hamulec postojowy: zwolniony” z kodu widać tylko w trybie deweloperskim, więc gracz nie dostaje klawisza. **Drugie miejsce rezygnacji.** |
| 1:00 | Jazda bez celu i zapłaty. | Giełda jest pod: mała mapa, „Baza”, „Giełda zleceń”, przewinięcie listy, wybór, „Przyjmij zlecenie”, „Jedź”. Siedem kroków, żaden nie jest pokazany. |
| 3:00 | Zlecenie „ETAP2-POWROT”, „Klient: brak danych”, wiersz ucięty na dole listy. | Nie wygląda jak praca. Nazwy należą do działów interfejs i kariera. |
| 5–12 min | Trasa ok. 10 km, łuki, rondo, węzeł. | Zestaw 38,5 t hamuje długo, naczepa ścina łuk. Gracz dowiaduje się tego z błędu. |
| ok. 13 min | „Start cofania · godz. 12 · 8 m · Ustaw ciągnik na linii przodem do flagi”. | Nie wiadomo, że teraz trzeba się zatrzymać, włączyć wsteczny i którym klawiszem. **Trzecie miejsce rezygnacji.** |
| ok. 15 min | Żółty przycisk „Potwierdź rozładunek”, potem mały pasek z kwotą. | Przycisk działa myszą, a gracz trzyma klawiaturę lub pada. Nagroda jest cicha (dział kariera). |

## 10 pomysłów

Skala 1–5. Radość: więcej = lepiej. Praca i ryzyko: mniej = lepiej.

| # | Pomysł | Radość | Praca | Ryzyko | Wybór |
|---|---|---|---|---|---|
| 1 | „Pierwszy kurs” jako pierwsza pozycja menu, z gotowym zleceniem do przyjęcia jednym przyciskiem | 5 | 2 | 2 | **tak** |
| 2 | Jedna podpowiedź naraz we właściwej chwili, z aktualnym klawiszem | 5 | 3 | 2 | **tak** |
| 3 | Prowadzenie cofania krok po kroku w istniejącym pasku rampy | 5 | 2 | 2 | **tak** |
| 4 | Powtórka śladu naczepy z ostatnich 50 m z góry | 4 | 4 | 2 | później |
| 5 | Ponowienie cofania od „Start cofania” bez kary | 4 | 3 | 3 | później |
| 6 | Wiadomość od magazyniera z opisem prawdziwych punktów przy bramie | 4 | 2 | 2 | później |
| 7 | Kurs powrotny znaną drogą z wyłączonym GPS | 3 | 2 | 1 | później |
| 8 | Rozładunek także z pada i klawiatury | 3 | 2 | 3 | zgłoszone działowi interfejs |
| 9 | Obrys miejsca postoju naczepy na asfalcie | 4 | 3 | 3 | później, z działem swiat |
| 10 | Osobna lekcja na placu manewrowym | 2 | 4 | 2 | nie: odsuwa prawdziwą pracę |

Pomysły 1–3 tworzą jedną rzecz: prowadzenie przez pierwszy kurs.

## Uwagi Astry

| Uwaga | Decyzja |
|---|---|
| Brak oczywistego początku, dominujący przycisk „Pierwszy kurs — 246 zł” | Przyjęta. Pozycja w menu pojawia się pierwsza i jest zaznaczona. Wygląd menu zostaje działowi interfejs. |
| Surowe nazwy w zleceniu | Przyjęta jako prawdziwa (`card.jpg`, `DispatchBoard.Detail`), ale to zadanie 2 z planu: interfejs i kariera. |
| Postojowy bez instrukcji, zwłaszcza na padzie | Przyjęta. Potwierdzona w kodzie. Podpowiedź stoi do zwolnienia hamulca i potem nie wraca, zgodnie z zasadą reżysera. |
| Cofanie tłumaczone tekstem, obrys i ponowienie | Częściowo. Tekst podaje teraz jedną czynność i klawisz. Obrys i ponowienie to pomysły 5 i 9. |
| Wypłata ma rangę komunikatu | Przyjęta, oddana działowi kariera (zadanie 6). |
| Powrót z pamięci, instrukcja od magazyniera, ślad naczepy | Przyjęte na później: pomysły 7, 6, 4. |
| Wyciąć wybór etapu z menu | Zgoda co do kierunku, decyzja należy do interfejsu. Producent i testy nadal używają wyboru odcinka. |
| „Kwestionuję priorytet planu” | Odrzucona: plan już stawia pierwszy kurs na początku, Astra go nie czytała. |
| Test na 10 osobach z progami | Przyjęty jako wzór odbioru, bez wykonania. Wymaga ludzi i decyzji producenta. |

## Co zbudowano: prowadzenie przez pierwszy kurs

- Menu nowego gracza zaczyna się od zaznaczonej pozycji „Pierwszy kurs”. Start jest w punkcie odbioru kursu, a nie na trasie, bo zwykły start z menu stoi poza placem i giełda nie ma tam ofert.
- Po ok. 1,5 s otwiera się giełda z wybranym kursem startowym i fokusem na „Przyjmij zlecenie”. Po przyjęciu mapa zamyka się sama.
- Kurs startowy to dane: `Gameplay/Resources/Nav/first_course.authored.json`, pole `courseId`. Region i miejsce startu wynikają z wpisu tego kursu. Teraz jest tam `etap2-powrot`; po dodaniu krótkiego kursu wystarczy zmienić jedno słowo. Podpowiedzi działają dla każdego pierwszego kursu.
- Kolejność podpowiedzi: słowo dyspozytora, postojowy, bieg D (tylko gdy trzeba), gaz, GPS, wcześniejsze hamowanie, szeroki łuk, „Start cofania”, zatrzymanie, wsteczny, cofanie (pierwsze 8 m), postojowy, potwierdzenie, wypłata.
- Wykonana podpowiedź nie wraca, także po ponownym uruchomieniu. Przy rampie zostaje wtedy zwykły pasek gry.
- Przy rampie podpowiedź zastępuje samą instrukcję w istniejącym pasku, więc godzina i odległość zostają. Dokładniejsze komunikaty rampy („Naczepa wystaje poza pole…”) mają pierwszeństwo.
- Klawisz pochodzi z bieżących przypisań. Klawiatura lub pad: to, czego gracz użył ostatnio. Z podłączoną kierownicą: „pedał gazu lub W”.
- Wyłączenie: Ustawienia, sekcja HUD, „Podpowiedzi pierwszego kursu”.
- Postęp: `first_course.txt` w katalogu danych gry. Zapis z jakimkolwiek kursem i bez tego pliku nie dostaje ani pozycji menu, ani podpowiedzi.
- Porzucony kurs: cisza do końca sesji, menu proponuje go ponownie.

Sprawdzone bez Unity: testy `dotnet test` i kompilacja kodu gry kompilatorem C# z bibliotekami Unity 6000.3.28f1. To nie zastępuje importu i testów w Unity.

Pliki: `Gameplay/FirstCourseGuide.cs` (czysta logika), `Gameplay/FirstCourseCoach.cs` (warstwa Unity), testy `tools/first-course-runner`. Małe zmiany w plikach innych działów: `DispatchBoard.cs`, `FullMapView.cs`, `DeliveryReceiptView.cs`, `PcSettingsPanel.cs`.

## Wyjście z cofania dla każdego (logika gotowa, przycisków jeszcze nie ma)

`Gameplay/DockAttempts.cs` liczy próby w każdym kursie. Nieudana próba to wyjazd do przodu o 12 m po cofaniu albo użycie „Spróbuj od nowa” po cofnięciu co najmniej 2 m (`WORKING_VALUE`). Krótkie poprawki do przodu się nie liczą.

Dla działu jazda, w `DeliveryDockAdapter`:
- `PlaceAtReverseStart` i `PlaceInDock`: tu trzeba podpiąć ustawienie zestawu. Funkcja zwraca `false`, gdy miejsce jest zajęte. Bez podpięcia wyjście nie jest oferowane.
- `CanRetry`, `CanHandOver`: czy pokazać przycisk. Drugi pojawia się po dwóch nieudanych próbach.
- `TryAgain()`, `HandOver()`: wywołanie z przycisku.

Dla działu kariera: `Attempts.HandedOver` znaczy „bez premii za manewr”. Nie jest zapisywane, więc wczytanie gry zeruje próby.

## Co obejrzeć w grze (wszystko UNVERIFIED, bez Unity)

Czysty profil: ustaw `KAMION_DATA_DIR` na pusty folder. Skrót bez menu: `-scene dw678-06 -first_course 1` (region musi być pierwszym kaflem kursu startowego).

1. Menu: „Pierwszy kurs” jest pierwszy i zaznaczony, reszta lewej kolumny mieści się w panelu.
2. Start stoi na placu przy DW678. Giełda otwiera się sama, wiersz kursu jest widoczny w całości, Enter przyjmuje zlecenie, mapa się zamyka.
3. Najpierw słowo dyspozytora (5 s), potem „Trzymaj hamulec (S) i zwolnij postojowy: Spacja”. Znika po naciśnięciu. Po zmianie klawisza i po użyciu pada tekst się zmienia.
4. Podpowiedzi o hamowaniu i szerokim łuku przychodzą na czas. Progi to `WORKING_VALUE`: droga hamowania z 1 m/s² i 3 s reakcji, łuk od 200 m.
5. Cofanie: jeden pasek, bez nakładania. Najdłuższy tekst mieści się przy 1280×720.
6. „Kliknij „Potwierdź rozładunek”” stoi nad przyciskiem, a tekst o wypłacie nad pokwitowaniem i znika po 12 s.
7. Stary zapis: menu bez nowej pozycji, żadnych podpowiedzi.
8. Wyjście w połowie drogi: „Kontynuuj pierwszy kurs” przywraca zestaw także wtedy, gdy zapis jest w innym kaflu niż start.
9. Profiler: brak alokacji w jeździe, gdy podpowiedź się nie zmienia.

## Znalezione po drodze

- Zwykły start z menu w `dw678-06` ustawia zestaw na trasie, poza placem odbioru. Doświadczony gracz musi więc dojechać na plac, zanim zobaczy ofertę (dla producenta i działu kariera).
- „Potwierdź rozładunek” nie ma w kodzie obsługi pada ani klawisza jazdy, a wizja reżysera wymaga gry bez myszy (dla działu interfejs). Tekst „Kliknij” trzeba wtedy zmienić.
