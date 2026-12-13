# Szwy ADR 0372

| Bok | Przecięcia grafu | Najważniejsze punkty | Odbiór pary |
| --- | ---: | --- | --- |
| N / 589055 | 4 | Zabłudowska 1279979837, (783980,969 / 589055), Z 154,32 m. Dodatkowo Liniowa, Kolonia Dojlidy i Kuriany. | NMT 2025 i SHA obu wspólnych arkuszy zgodne z planem Dojlid-Stoczni. Porównanie produktów sąsiada `UNVERIFIED`. |
| E / 785163 | 8 | Szosa Zabłudowska 70546013, (785163 / 587932,956), Z 153,63 m oraz dwa wyloty serwisowe z placu 264843214. | Sąsiad poza planem. Weryfikacja portalu i zapory w Win64 `UNVERIFIED`. |
| S / 587007 | 7 | Wiejska, Pogodna, Topolowa, Leśna oraz trzy wyloty bez nazwy. | Sąsiad poza planem. |
| W / 783115 | 5 | Wiejska i równoległy wylot bez nazwy są oddalone o 0,453 m. Dalsze wyloty to Brzegowa, Holownicza i Wigierska. | NMT 2025 i SHA obu wspólnych arkuszy zgodne z planem Dojlid-Górnych. Porównanie produktów sąsiada `UNVERIFIED`. |

`seam-exits.csv` zawiera inwentaryzację po przycięciu do bbox. `seam-nmt-pins.csv` porównuje bajty źródłowe z manifestami ingestu. Do odbioru z sąsiadem potrzebne są jego publicznie przekazane produkty oraz uruchomienie `tools/worldgen/qa/seams.py --tiles <para>` i przejazd w Win64. Para bliskich osi na W wymaga sprawdzenia przekroju i zapór w scenie. `edge-closures.log` wykazał 0 podejrzanych par na tym kaflu przed ResolveClosures.
