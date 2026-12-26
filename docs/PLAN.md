# PLAN — jedna kolejka zadań

Kolejność ustala producent. Stan: czeka / w toku / do odbioru / gotowe. Opis sceny po scenie: `docs/studio/rezyser.md` („Idealne pierwsze 15 minut”). Uzasadnienia i miary: `docs/studio/kolejka-propozycje.md`.

**Zasada:** najpierw nowy gracz dochodzi do wypłaty, potem chce wziąć drugi kurs, potem wraca następnego dnia. Dopiero wtedy powiększamy świat.

| # | Zadanie | Dział | Stan |
|---|---|---|---|
| 1 | Ok. 35 poprawek błędów gry i automatyczna próba dwóch kursów | silnik | gotowe, w main (26.12); próba dwóch kursów w studio-integ |
| 2 | Zlecenie bez nazw technicznych, mapa całej trasy z A i B | interfejs, kariera | gotowe w grze (26.12) |
| 3 | Menu główne: „Pierwszy kurs” albo „Kontynuuj” (wzór ETS2) | interfejs | działa, ale **styl odrzucony 26.12**; dwie nowe propozycje w toku (fala 9) |
| 4 | Pierwszy kurs „Przejmij zestaw”: ostatnie 4–5 km `etap2-powrot`, 10–15 minut | kariera, swiat | gotowe w grze, plac przy Mazowieckiej (26.12) |
| 5 | Jedna podpowiedź naraz, klawisz zgodny z urządzeniem | pierwsza-godzina | gotowe w grze |
| 6 | Czysty ekran jazdy: bez „Klaksonu”, GPS zwinięty na placu | interfejs | „Klakson” usunięty; GPS na placu czeka |
| 7 | Cofanie, którego można się nauczyć: obrys, „Spróbuj od nowa”, „Oddaj placowemu” | jazda, pierwsza-godzina | gotowe w grze |
| 8 | Finał i wypłata na jednym ekranie z następnym kursem | kariera, interfejs | gotowe w grze |
| 9 | Próba z pięcioma nowymi osobami | gracze, rezyser | właściciel znajdzie znajomych; czeka na wybór menu i build próby |
| 10 | Żywy kilometr: auta z naprzeciwka, najpierw na prostej | swiat, silnik | gotowe na prostych, auta mają nieruchome koła |
| 11 | Zakład i trzy punkty orientacyjne ze wskazówkami dyspozytora | swiat | wskazówki gotowe, zakład czeka |
| 12 | Ślad naczepy z góry po cofaniu | jazda | gotowe w grze |
| 13 | Kurs z pamięci bez GPS za premię | kariera | gotowe w kodzie, w grze UNVERIFIED |
| 14 | Palety, Jeżewo i stały klient | kariera, swiat | drogi w toku (codex-integ-kursy-s25) |
| 15 | Inny dzień w pracy: deszcz, zmierzch, godzina | swiat, jazda | czeka |

## W tle
Generator dróg i jego przyspieszenie, za wąskie miejsca dla TIR-a, brama magazynu. Mogą się dokończyć, ale nie wyprzedzają punktów 1–8.

## Nie robimy, dopóki 1–9 nie są gotowe
Etapy 3–6, uproszczone Podlasie, kolejne kierunki, nowe klasy reguł bez miejsca na ekranie, mandaty, głód, zatrudnianie kierowców.

## Z drugiej oceny Astry na prawdziwych zrzutach (26.12)
Zgodne głosy, więc na początek kolejki. Oceny: menu 8/10, jazda 6/10, cofanie 4/10, rozpoznawalność miejsca 4/10, pokusa drugiego kursu 4/10.

| # | Zadanie | Dział | Stan |
|---|---|---|---|
| 16 | Instruktor cofania: jedna trafna instrukcja naraz, duża kamera, mniej liczb | jazda | w main, 17/30 na prawdziwej rampie; poprawa w toku (instruktor2) |
| 17 | Prędkość, bieg i ograniczenie czytelne jednym spojrzeniem; GPS w trzech stanach; wypłata pokazuje zysk | interfejs | gotowe w grze (26.12) |
| 18 | Czynny zakład, trzy zapamiętywane miejsca, wzór pobocza, dopracowane światło dnia | swiat | w toku (codex-zywy-zaklad-s25) |
| 19 | Kabina z charakterem: dokument z nazwą odbiorcy, ślady użytkowania, rzecz po zmienniku | swiat, jazda | czeka |
| 20 | „Ładnie, cała naczepa na asfalcie”: komentarz po prawdziwie udanym łuku | jazda | czeka |
