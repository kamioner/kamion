# Raport szwów offline

Węzły po stronie Dojlid Górnych, na podstawie przypiętego grafu OSM oraz miejscowego NMT 2025.

| Bok | Sąsiad | Graf sąsiada w rewizji zadania |
| --- | --- | --- |
| N | bialystok-dojlidy-kolonia | brak, szew UNVERIFIED |
| E | bialystok-dojlidy-zabludowska | brak, szew UNVERIFIED |
| S | bialystok-dojlidy-solniczki | brak, szew UNVERIFIED |
| W | bialystok-dojlidy-izabelin | brak, szew UNVERIFIED |

| Bok | Way OSM | Nazwa | Klasa | E [m] | N [m] | Z NMT [m] | Pasy w grafie | Oneway |
| --- | ---: | --- | --- | ---: | ---: | ---: | ---: | --- |
| N | 207875307 | Skowronkowa | residential | 782417.121 | 589055.000 | 151.100 | 2 | no |
| N | 208233689 | Milowa | residential | 782803.487 | 589055.000 | 158.110 | 2 | no |
| N | 208272039 | Daliowa | residential | 781716.576 | 589055.000 | 155.030 | 2 | no |
| N | 210286202 |  | residential | 783069.913 | 589055.000 | 155.900 | 2 | no |
| N | 349660706 | Dojlidy Górne | tertiary | 781854.476 | 589055.000 | 152.830 | 2 | no |
| N | 379719601 | Bajeczna | residential | 781485.089 | 589055.000 | 153.400 | 2 | no |
| N | 481776959 | Solnicka | residential | 781296.848 | 589055.000 | 157.040 | 2 | no |
| E | 197348494 | Holownicza | residential | 783115.000 | 588230.500 | 157.400 | 2 | no |
| E | 208233682 | Brzegowa | residential | 783115.000 | 587916.270 | 154.910 | 2 | no |
| E | 210287381 | Wigierska | residential | 783115.000 | 588735.945 | 158.200 | 2 | no |
| E | 461131659 | Wiejska | unclassified | 783115.000 | 587045.272 | 156.000 | 2 | no |
| E | 538815014 |  | residential | 783115.000 | 587045.725 | 155.970 | 2 | no |
| S | 1066411549 | Zimowa | residential | 782867.029 | 587007.000 | 155.810 | 2 | no |
| S | 1066411550 |  | service | 782943.397 | 587007.000 | 156.340 | 2 | no |
| S | 1134437663 |  | service | 781783.574 | 587007.000 | 156.650 | 2 | no |
| S | 1163003140 |  | service | 782009.812 | 587007.000 | 160.320 | 2 | no |
| S | 1428931793 | Tymiankowa | residential | 782204.902 | 587007.000 | 161.720 | 2 | no |
| S | 208232951 | Pszeniczna | residential | 782254.886 | 587007.000 | 161.790 | 2 | no |
| S | 256316807 | Białostocka | tertiary | 781711.546 | 587007.000 | 155.950 | 2 | no |
| S | 256317009 |  | residential | 781507.511 | 587007.000 | 153.050 | 2 | no |
| S | 462217538 | Zielone Jabłuszko | residential | 782157.000 | 587007.000 | 161.520 | 2 | no |
| S | 462217540 |  | service | 782323.676 | 587007.000 | 161.240 | 2 | no |
| S | 700400166 | Letnia | residential | 782930.612 | 587007.000 | 156.160 | 2 | no |
| S | 700400169 | Wiosenna | residential | 783071.521 | 587007.000 | 156.280 | 2 | no |
| S | 926385511 | Majowa | residential | 783017.839 | 587007.000 | 155.560 | 2 | no |
| W | 1447656739 |  | service | 781067.000 | 588049.350 | 153.490 | 2 | no |
| W | 1447656740 |  | service | 781067.000 | 588027.332 | 153.390 | 2 | no |
| W | 208415200 | Olmoncka | tertiary | 781067.000 | 588000.101 | 153.470 | 2 | no |
| W | 208415202 |  | residential | 781067.000 | 587904.757 | 153.950 | 2 | no |
| W | 977514049 | Adama Mickiewicza | tertiary | 781067.000 | 588332.800 | 156.710 | 2 | no |

Odchylenie położenia czterech głównych punktów względem karty wynosi maks. 0,004 m przy porównaniu współrzędnych zaokrąglonych w karcie. Na wschodzie Wiejska i sąsiednia droga osiedlowa przecinają bok z odstępem 0,453 m w osi N.

Model przedimportowy zapór wskazuje dwie pary ze stykiem wierszy. Obie są oznaczone jako rozdzielane przez ResolveClosures. S to 1066411550 × 700400166, E to 461131659 × 538815014. Żadna para nie dotyczy głównego wylotu Białostockiej.

Wyjątki bazowe repozytorium pozostają poza tym pomiarem. Odbiór geometrii sąsiada, niwelety, pasów i kierunków w GLB oraz jazda przez granicę pozostają UNVERIFIED.

Indeksy ingest sąsiadów mają ten sam pin NMT 2025. Na każdy bok przypadają dwa wspólne arkusze NMT i dwa ORTO z identycznym SHA-256 po obu stronach w planie. [Porównanie indeksów](szwy-indeksy.json)
