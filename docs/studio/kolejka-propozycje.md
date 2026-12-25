# Propozycja kolejki dla `docs/PLAN.md`

Autor: dział `rezyser`, 25.12.2026. `docs/PLAN.md` zmienia tylko producent. Szczegóły scen: `docs/studio/rezyser.md`. Źródła: `docs/research/gracze-i-konkurencja.md`.

**Zasada kolejności:** najpierw nowy gracz dochodzi do wypłaty, potem chce wziąć drugi kurs, potem wraca następnego dnia. Dopiero wtedy powiększamy świat.

**Od razu, poza kolejką:** właściciel odnawia licencję Unity (`HANDOVER.md`, 25.12 23:35). Bez tego niczego poniżej nie da się odebrać w grze.

## 15 zadań
| # | Zadanie | Dział | Dlaczego w tym miejscu | Po czym w grze poznamy, że się udało |
|---|---|---|---|---|
| 1 | **Odbiór ok. 35 poprawek błędów** i automatyczna próba: nowa gra, dwa kursy, zapis, restart, wypłata | silnik | Wszystko inne staje na tym kodzie. Są tam błędy salda i GPS po wypłacie. | Dwa kursy pod rząd kończą się wypłatą, po restarcie saldo zgadza się co do grosza. |
| 2 | **Zlecenie bez nazw technicznych**: nazwy firm, miejsc, dystans, czas, kwota; mapa całej trasy z A i B; zaznaczony wiersz widoczny w całości | interfejs, kariera | Tanie, a psuje pierwsze wrażenie. Zgadza się kilka działów. | Po 5 sekundach patrzenia na kartę osoba mówi, co wiezie, dokąd i za ile. Nigdzie nie ma „ETAP2”, „Dw678 06” ani „brak danych”. |
| 3 | **Menu główne**: „Pierwszy kurs” albo „Kontynuuj”, reszta niżej; narzędzia testera ukryte | interfejs | Drzwi do gry. Układ można przygotować od razu, wygląd czeka na wzór i zgodę właściciela. | Od włączenia gry do kabiny wystarczą dwa naciśnięcia Enter. |
| 4 | **Pierwszy kurs „Przejmij zestaw”**: krótki odcinek istniejącej trasy, start z podpiętą naczepą | kariera, swiat | Dzisiejszy kurs nie mieści się w 15 minutach. Skrócenie daje szybką pierwszą nagrodę. | Pełny przejazd od karty do wypłaty trwa 10–15 minut. |
| 5 | **Jedna podpowiedź naraz**: postojowy, ruszenie, szeroki łuk, wsteczny, rozładunek; klawisz zgodny z urządzeniem | pierwsza-godzina | Bez tego gracz stoi z czerwonym „POSTOJOWY”. | Nowa osoba rusza w ciągu 45 sekund bez pomocy. Podpowiedź znika po wykonaniu. |
| 6 | **Czysty ekran jazdy**: bez „Klaksonu”, GPS zwinięty na placu, czytelna prędkość | interfejs | Małe. Odsłania drogę przed pracą nad ruchem i cofaniem. | Na zrzucie z jazdy nic nie zasłania pasa ruchu ani lusterek. Prędkość da się odczytać jednym spojrzeniem. |
| 7 | **Cofanie, którego można się nauczyć**: obrys miejsca, punkt powrotu, „Spróbuj od nowa”, „Oddaj placowemu” | jazda, pierwsza-godzina | Najtrudniejszy moment i najłatwiejsze miejsce, by się poddać. | Każdy próbujący dochodzi do wypłaty, nikt nie zaczyna kursu od nowa z powodu rampy. |
| 8 | **Finał i wypłata na jednym ekranie** z następnym kursem | kariera, interfejs | Kurs powrotny jest już w danych. To najkrótsza droga do drugiego kursu. | Po wypłacie jednym przyciskiem bierze się `etap2-tam` i GPS od razu prowadzi. |
| 9 | **Próba z pięcioma nowymi osobami** na punktach 1–8, potem poprawki | gracze, rezyser | Sprawdza nasze domysły, zanim dołożymy kolejne rzeczy. Wymaga zgody i pomocy właściciela. | 4 z 5 dochodzi do wypłaty, 3 z 5 samo bierze drugi kurs. |
| 10 | **Żywy kilometr**: auta z naprzeciwka na prostym odcinku trasy kursu (D103) | swiat, silnik | Pusta droga to nasza największa wada w świecie. Prosta bez skrzyżowań ogranicza ryzyko. | Gracz mija co najmniej 5 aut, w 20 przejazdach nie ma stłuczki z winy komputera, płynność nie spada poniżej celu. |
| 11 | **Jeden zakład i trzy prawdziwe punkty orientacyjne** ze wskazówkami dyspozytora | swiat | Zamienia skalę 1:1 w pomoc przy pracy. | 4 z 5 osób trafia do bramy ze wskazówki, z wyłączonym GPS na ostatnich 300 m. |
| 12 | **Ślad naczepy po cofaniu** pod prawdziwą rampą | jazda | Zostaje po próbie, bo finał działa też bez niego. To nasza historia do opowiedzenia. | Po manewrze widać z góry ślad i najciaśniejsze miejsce. Gracz umie wskazać, gdzie popełnił błąd. |
| 13 | **Kurs z pamięci**: znana trasa bez GPS za premię | kariera | Tani powód, by przejechać tę samą drogę ponownie. | Po dwóch przejazdach pojawia się taka oferta. Gracz kończy ją bez mapy i widzi premię. |
| 14 | **Trzeci i czwarty kurs oraz stały klient**: palety, potem Jeżewo; nowe oferty po 3 dostawach (D102) | kariera, swiat | Dopiero gdy dwa kursy działają i cieszą. Wymaga przebudowy kafli i jazdy próbnej. | Gracz ma 4 różne kursy, a po trzeciej dostawie widzi nową, lepszą ofertę i wie, czemu ją dostał. |
| 15 | **Inny dzień w pracy**: deszcz, zmierzch i godzina wynikające z kursu | swiat, jazda | Najtańsza różnorodność na tych samych drogach. | Trzy kursy tą samą trasą wyglądają i prowadzą się wyraźnie inaczej. Mokra droga wydłuża hamowanie. |

## Zależności
- 4, 7 i 8 wymagają jednego wspólnego przejazdu od menu do wypłaty. Odbierać razem.
- 5 zależy od 4, bo podpowiedzi są przypięte do konkretnego odcinka.
- 10 i 11 robić na **tym samym** odcinku co 4, żeby nowy gracz je zobaczył.
- Równolegle od razu: 2, 3 (układ), 6 i wybór miejsca do 4.

## Zmiany względem obecnego planu
- Poprawki błędów idą na początek, bo wszystko stoi na tym kodzie.
- Ruch zostaje, ale najpierw tylko na prostej. Skrzyżowania i ronda po odbiorze tej części.
- Trzy następne kursy przesuwają się za próbę z ludźmi. Trwające zlecenia mogą się dokończyć, ale nie wyprzedzają punktów 1–8.

## Nie robić, dopóki 1–9 nie są gotowe
- Etapy 3–6, uproszczone Podlasie i kolejne kierunki.
- Nowe klasy reguł bez miejsca na ekranie. Około 98 z 196 plików rozgrywki już dziś nie ma użycia w grze.
- Paliwo jako obowiązek, mandaty, głód, zatrudnianie kierowców i rozbudowana księgowość.

## Decyzje dla właściciela (klikalne, nie w nocy)
1. Wzór i wygląd menu głównego.
2. Kto zagra w próbie z punktu 9.
3. Później: czy dyspozytor dostaje nagrany głos (dziś zgoda obejmuje tylko nawigację).

## Pewność
Kolejność to ocena reżysera na podstawie zrzutów, kodu i badań, bez grania. Liczby w miarach to propozycje (WORKING_VALUE). Wielkości pracy nie podajemy, bo działy nie sprawdziły jeszcze swoich części. Punkty 4 i 10 mają największą niewiadomą: miejsce startu na prawdziwej drodze i zachowanie ruchu w Unity są UNVERIFIED.
