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
| Postojowy bez instrukcji, zwłaszcza na padzie | Przyjęta. Potwierdzona w kodzie. Podpowiedź wraca też przy próbie ruszenia z zaciągniętym hamulcem. |
| Cofanie tłumaczone tekstem, obrys i ponowienie | Częściowo. Tekst podaje teraz jedną czynność i klawisz. Obrys i ponowienie to pomysły 5 i 9. |
| Wypłata ma rangę komunikatu | Przyjęta, oddana działowi kariera (zadanie 6). |
| Powrót z pamięci, instrukcja od magazyniera, ślad naczepy | Przyjęte na później: pomysły 7, 6, 4. |
| Wyciąć wybór etapu z menu | Zgoda co do kierunku, decyzja należy do interfejsu. Producent i testy nadal używają wyboru odcinka. |
| „Kwestionuję priorytet planu” | Odrzucona: plan już stawia pierwszy kurs na początku, Astra go nie czytała. |
| Test na 10 osobach z progami | Przyjęty jako wzór odbioru, bez wykonania. Wymaga ludzi i decyzji producenta. |
