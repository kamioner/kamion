# Bagnówka | przejazd z Wygody do granicy Pieczurek

**Rekomendacja: kafel przejazdowy.** Południowa granica przecina obwiednię ronda. Nie domykać pierścienia na szwie ani nie prowadzić ruchu z ronda pod prąd w Brzechwy. Na wschód od ronda Chełmońskiego zmienia klasę. Wschodnia krawędź kafla leży dużo dalej.

## Jak czytać dowody

- SOURCED [regions.py, karta] EPSG:2180 E/N, prostokąt 781067–783115 × 595199–597247, kotwica 782091 / 596223. Wysokości kamer do pobrania z NMT przez lidera.
- [drogi.csv](drogi.csv) — © [autorzy OpenStreetMap](https://www.openstreetmap.org/copyright), ODbL 1.0, lokalny podlaskie-261108.osm.pbf. 1142 rekordy dróg, punktów, barier i znaków. Prefiks n oznacza node, liczba bez prefiksu way. Współrzędne zaokrąglone do 0,01 m przed przecięciem, zachowane końcówki poza polem. Wyciąg obiektów, bez relacji zakazów skrętu. Filtr wstępny według pierwszego wierzchołka w okolicy kafla może pominąć długie odcinki. Lokalna kopia miejskiego drogi_osie.geojson ma 41 obiektów, 0 przecięć. Nie potwierdza stanu organizacji ruchu.
- Źródło danych: GUGiK, ortofotomapa RGB 2024, 0,25 m, arkusze 81427_1393450_N-34-107-C-b-2-1 i 81427_1393451_N-34-107-C-b-2-2 z lokalnego cache Bojary i d67-etap4. [Geoportal](https://www.geoportal.gov.pl/). Góra = północ siatki. Turkus = wybrane osie OSM, czerwień = granica S. Obrazy porównawcze obejmują też bezpośrednie otoczenie szwu.

| Zakres | Raster | Z osiami | E/N lewego górnego rogu | m/px |
|---|---|---|---|---|
| Chełmońskiego | [O0](o0.jpg) | [G0](g0.jpg) | 781064 / 595340 | 0,5 |
| Rondo | [O1](o1.jpg) | [G1](g1.jpg) | 781440 / 595310 | 0,25 |
| Ustronna | [O2](o2.jpg) | [G2](g2.jpg) | 781067 / 596460 | 0,5 |
| Kafel | [O3](o3.jpg) | [G3](g3.jpg) | 781067 / 597247 | 2048/960 |

## Oś i rozbieżności

![Rondo z osiami i szwem](g1.jpg)

- SOURCED [249688956, O0] Od W 781067 / 595262,24 asfalt, oświetlenie, dwa pasy łącznie, ruch dwukierunkowy. Oznakowane przejścia na osi m.in. E 781154,09, 781283,75 i 781443,40. Na zachodnim rozdzieleniu wjazd 542953701 i wyjazd 542953700 po jednym pasie. Bez potwierdzonego dodatkowego lewoskrętu. Na O0 poszerzenia przy krawędzi, bez jednoznacznego rozgraniczenia pełnych zatok. Nie wydłużać ich w trzeci pas. Przystanki 086, 071, 072 z wiatami, 088 bez wiaty, wszystkie z ławką i koszem [n3025153713, n3024617734, n3024617733, n5320136310].
- SOURCED [O1, G1, 532791883, 623065485, 558751009, 623065486] Jeden pas wokół trawiastej wyspy z jasnym pierścieniem. Oś biegnie przeciwnie do wskazówek zegara. ESTIMATED środek 781558,33 / 595211,24 i R osi 12,87 m z dopasowania okręgu metodą najmniejszych kwadratów do 21 różnych punktów. Promień toru naczepy UNVERIFIED. Na S według karty pierścień przecina N 595199 przy E 781554,50 i 781562,25, wlot Brzechwy 542953705 przy 781569,96 (asfalt, oświetlenie, jeden pas ku rondu, 40 km/h). Drugi południowy wylot ocenić z Pieczurkami.
- SOURCED [542953706/707, 302577587, O1] Wschodni wyjazd 542953706 i wjazd 542953707 rozdzielone wyspą. ESTIMATED po jednym pasie, dalej 1+1. Asfalt, 40 km/h i oświetlenie na 302577587. Parking na północy ma własne alejki. Na O1 zebry przecinają rozdzielone jezdnie parami [n5249037604, n5249037607 oraz n5249037616, n5249037619]. Tworzyć po jednej przeprawie z azylem na ramię. Węzły na wschodzie nie opisują pełnego malowania. Na zachodzie n5249037604 ma signals=no. Sygnalizacja, B-16, B-18 i B-20 na głównej osi UNVERIFIED. Nie wstawiać znaków z samej klasy drogi.
- **Różnice** [G1] przebieg ronda zgodny wizualnie, lecz wąskie trójkąty między osiami obejmują też bruk i pasy. Nie wypełniać całego trójkąta zielenią. [G2] Na zachód od Ustronnej między N 596290 i 596350 graf prowadzi alejkami przez widoczny na zdjęciu plac budowy. Zachować graf do aktualizacji podkładu. Po przeciwnej stronie rząd pojazdów bez odpowiadającej siatki alejek. Nie generować tam publicznego skrótu. Daty warstw różne, brak podstaw do przesuwania osi ronda.
- SOURCED [G3, drogi.csv] Kontrola N na Wiślanej (29315421, asfalt, E 781560,24) i Niemeńskiej (29315420, E 782139,67). E na Bagnówce-Kolonii (199912542, N 596955,75, zagęszczona). Łucji Prus 200036583 również zagęszczona, 200036591 piasek. Kluka zmienia nawierzchnię od asfaltu 208050459 (40 km/h), przez kostkę 208050460 (20), po zagęszczoną 208276000 i grunt 207654837. Nie rozszerzać asfaltu na otwarte pola.

## Kadry i reguły wizualne

[Manifest](manifest.csv) — 44 miniatury Wikimedia Commons, numery F odpowiadają kolejności przeglądu, F39 pominięty jako wnętrze. 43 × Rakoon [CC0](https://creativecommons.org/publicdomain/zero/1.0/), F21 Grzegorz Bednarski [CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/), miniatura Commons bez dodatkowego kadrowania. Wyłącznie referencje. Nie przenosić pikseli, napisów ani marek do gry. E/N z geotagów Commons zaokrąglone do metra. Najbliższa nazwana droga i dystans są pomocą w wyszukiwaniu, nie identyfikują adresu. Kierunki zdjęć UNVERIFIED. Pokrycie skupione na południu i osi Kluka, bez potwierdzonych ujęć na północnym szwie i samej Brzechwy poza rondem.

- SOURCED [F00–05] Przy zachodnim dojeździe mieszać szare piętrowe kostki, jasną cegłę, balkony i strome czerwone dachy. W narożnikach niskie płoty, punktowo wysokie iglaki. Przy wschodnim ramieniu rozdzielić czerwony ciąg i szary chodnik pasem gruntu. Smukłe gięte latarnie.
- SOURCED [F06–14, F17–20] Głaz z tablicą, trzy poziomy okien dużego budynku i żółto-biały kościół z ostrą wieżą jako punkty orientacyjne. W nowszych uliczkach krótkie podjazdy, powtarzalne garaże, białe elewacje, grafitowe dachy i ciemne przęsła. Auta wzdłuż krawędzi ograniczają szerokość użytkową. F21 jest historyczny.
- SOURCED [F22–38, F40–44] Przy łuku podwójna linia i pojemniki, dalej żółte płyty dotykowe, czerwone wjazdy i koniec chodnika przy tablicach kierujących. Ku Kluka zostawić szerokie przerwy w zabudowie, kwitnące łąki i kępy samosiewów. ESTIMATED brzozy przy jasnych pniach i świerki w stożkowych grupach. Gatunki UNVERIFIED. Nie sadzić ciągłego szpaleru po obu stronach.

## Zlecenia i kamery

- „Łąkowy Skład” — fikcyjny plac po wschodniej stronie Ustronnej. ESTIMATED [O2/G2] styk placu i jezdni około 781184 / 596207 naprzeciw Bagiennej, dojazd od W po kostce 207654823 → 758896245. Pojazdy widoczne na placu, brak potwierdzonej krawędzi wjazdowej w grafie. Brama, prześwit, skręt i prawo wjazdu UNVERIFIED. Tylko tło.
- „Zacisze” — potencjalna obsługa budowy po zachodniej stronie, odrzucić dla ciężkiego zestawu. SOURCED [1499334369, 1421636148, 1421636149] wjazd 781226,47 / 596290,67 z Ustronnej 390640201, maxweight 3,5 t ze znaku, dalej private. Treść tarczy i wyjątki UNVERIFIED. Nie przenosić limitu na całą Ustronną.

Kamery ESTIMATED, azymut od północy siatki zgodnie z ruchem wskazówek, punkty osi do podglądu, bez walidacji kolizji.

| E | N | ° | Cel |
|---:|---:|---:|---|
|781067|595262,24|95|Wjazd od Wygody|
|781425,11|595240,28|94|Przystanki i zebra|
|781535,20|595227,84|135|Rozdzielenie zachodnie|
|781569,96|595199|340|Wlot Brzechwy i szew|
|781587,95|595217,07|270|Azyl i pierścień|
|781183,51|596206,65|110|Krawędź placu|
|783115|596955,75|255|Bagnówka-Kolonia ku zachodowi|

