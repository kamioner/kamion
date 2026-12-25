# PLAN — jedna kolejka zadań

Kolejność ustala producent. Stan: czeka / w toku / do odbioru / gotowe. Opis sceny po scenie: `docs/studio/rezyser.md` („Idealne pierwsze 15 minut”). Uzasadnienia i miary: `docs/studio/kolejka-propozycje.md`.

**Zasada:** najpierw nowy gracz dochodzi do wypłaty, potem chce wziąć drugi kurs, potem wraca następnego dnia. Dopiero wtedy powiększamy świat.

| # | Zadanie | Dział | Stan |
|---|---|---|---|
| 1 | Ok. 35 poprawek błędów gry i automatyczna próba dwóch kursów | silnik | gotowe, w main (26.12); próba dwóch kursów w studio-integ |
| 2 | Zlecenie bez nazw technicznych, mapa całej trasy z A i B | interfejs, kariera | łączenie i próba w Unity (studio-integ) |
| 3 | Menu główne: „Pierwszy kurs” albo „Kontynuuj” (wzór ETS2) | interfejs | łączenie i próba w Unity (studio-integ) |
| 4 | Pierwszy kurs „Przejmij zestaw”: ostatnie 4–5 km `etap2-powrot`, 10–15 minut | kariera, swiat | miejsce startu wskazane, próba w rundzie 2 |
| 5 | Jedna podpowiedź naraz, klawisz zgodny z urządzeniem | pierwsza-godzina | do odbioru w grze (studio-pierwsza-godzina) |
| 6 | Czysty ekran jazdy: bez „Klaksonu”, GPS zwinięty na placu | interfejs | czeka |
| 7 | Cofanie, którego można się nauczyć: obrys, „Spróbuj od nowa”, „Oddaj placowemu” | jazda, pierwsza-godzina | czeka na rundę 2 łączenia |
| 8 | Finał i wypłata na jednym ekranie z następnym kursem | kariera, interfejs | łączenie i próba w Unity (studio-integ) |
| 9 | Próba z pięcioma nowymi osobami | gracze, rezyser | czeka na 1–8 i właściciela |
| 10 | Żywy kilometr: auta z naprzeciwka, najpierw na prostej | swiat, silnik | czeka na rundę 2 łączenia |
| 11 | Zakład i trzy punkty orientacyjne ze wskazówkami dyspozytora | swiat | czeka |
| 12 | Ślad naczepy z góry po cofaniu | jazda | czeka |
| 13 | Kurs z pamięci bez GPS za premię | kariera | czeka |
| 14 | Palety, Jeżewo i stały klient | kariera, swiat | drogi w toku (codex-integ-kursy-s25) |
| 15 | Inny dzień w pracy: deszcz, zmierzch, godzina | swiat, jazda | czeka |

## W tle
Generator dróg i jego przyspieszenie, za wąskie miejsca dla TIR-a, brama magazynu. Mogą się dokończyć, ale nie wyprzedzają punktów 1–8.

## Nie robimy, dopóki 1–9 nie są gotowe
Etapy 3–6, uproszczone Podlasie, kolejne kierunki, nowe klasy reguł bez miejsca na ekranie, mandaty, głód, zatrudnianie kierowców.
