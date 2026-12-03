# ADR draft — Oznakowanie zamknięć krawędzi świata (B-038)

Status: propozycja po odbiorze offline, do sprawdzenia w Win64 High po przebudowie #12. Powiązane ADR 0082, 0141, 0169 i 0353.

## Decyzja

- Pełne zamknięcie jezdni dostaje poprzeczny rząd pojedynczych, szerokich tablic U-20b przed istniejącą zaporą betonową. Moduły mają 0,50 m wysokości, pola 0,25 m, naprzemienne barwy na obu licach, czerwone pola skrajne i zaokrąglenia w obrysie R30. Długości modułów wynoszą 0,75–2,75 m co 0,50 m. Górna krawędź leży 1,00 m nad poziomem przypisanym zaporze, w przewidzianym zakresie 0,9–1,1 m. „Tekst U-20” z backlogu rozstrzyga §11.2. Lico pozostaje bez napisu. [Dz.U. 2019 poz. 2311, zał. 4, s. 872–875](https://eli.gov.pl/api/acts/DU/2019/2311/text/I/D20192311-c2.pdf#page=347)
- Dwie czerwone soczewki U-35 sygnalizują pełne zamknięcie światłem stałym. Ustawienie po obu końcach, szczeliny modułów 0,02 m i parametry wyglądu lamp są `WORKING_VALUE`. Przykład soczewki Ø 0,20 m pochodzi z rys. 11.5.1 odnoszącego się do pachołka. Zgodność fotometryczna i dopasowanie konkretnej obudowy do wylotu mają status `UNVERIFIED`. [Zał. 4, s. 878–879 i 899–900](https://eli.gov.pl/api/acts/DU/2019/2311/text/I/D20192311-c2.pdf#page=374)
- U-3 wskazuje tor przejazdu przy zmianie kierunku, także w określonych układach robót. Zamknięcia w tej ścieżce zagradzają przejazd i nie wyznaczają objechania zapory. Dobór U-3 dla ewentualnego objazdu wymaga wskazania rzeczywistego toru i źródła. [Zał. 4, §2.3 i §11.2](https://eli.gov.pl/api/acts/DU/2019/2311/text/I/D20192311-c2.pdf#page=291), [GDDKiA, zarządzenie 18/2022, rys. IV.26](https://edziennik.gddkia.gov.pl/DU_GDDKIA/2022/18/oryginal/akt.pdf#page=113)
- Siatka nadal powstaje jeden raz z każdego elementu listy `ResolveClosures`. Soczewki mieszczą się w istniejącym submeshu farby. `TEXCOORD_1.x = -8` identyfikuje emisję ich czerwonego kanału w `WorldSurface`, między zakresem zwykłych fasad a flagą dalekiej sylwety. Emisja podlega ekspozycji i mgle. Dedykowane światło sceny ani źródło tekstury nie są potrzebne.

Sprostowanie z 2020 r. i nowelizacje z lat 2021, 2022 i 2026 wymienione w ELI nie zmieniają tu zastosowanych §2.3, §11.2 i §13.5. [ELI, wykaz powiązań](https://eli.gov.pl/eli/DU/2019/2311/ogl)

## Wynik offline

W C na zapisanym grafie 36 wyjść i 4 konflikty dają 34 rozstrzygnięte zapory i 0 konfliktów w obu wersjach. Liczba trójkątów siatek zapór wzrosła z 7 754 do 13 698. Pozostały po dwa submeshe na zaporę. Liczba soczewek wzrosła z 0 do 68. W Blenderze sprawdzono 12 zapór z sześciu kamer High clear/overcast na zapisanych GLB. Szczegóły, ograniczenia i procedura Win64 są w `artifacts/codex-b038-closures-s25/WYNIKI.md`.
