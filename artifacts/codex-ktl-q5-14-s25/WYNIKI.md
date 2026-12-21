# Q5-14 • miedze • D107 offline

**Odbiór otwarty.** Baza 34560b196c zawiera końcówki Q5-04–07 (5a4e449592, 764a752299, 9fdc33fb40, ddb5ca3f18). Gałąź Q5-13 przy sprawdzeniu kończyła się na bcf9719c7c bez nowej maski działek. Obecny export_batch.cover_masks rozpoznaje uprawę PTTR. Trwały source FIELD oznacza obiekt pokrycia. Nie potwierdza granicy ewidencyjnej. Brak podziału w danych daje brak miedzy.

## Integracja

KtlRoot czyta GRF1 raz. KtlSurfaces i KtlMargins stosują tę samą połowę szerokości drogi. KtlCover przekazuje boki wszystkich pierścieni FIELD przed zamianą kierunku do rasteryzacji. KtlMargins grupuje proste całkowite na siatce 4 cm i przecina przeciwne przedziały różnych ID na rozłącznym pokryciu v1. Pomija krawędzie bbox. Na stykach bierze maksimum wagi. Maska rodzaju w środku teksela wyłącza wodę i inne powierzchnie poza FIELD. Oś drogi wycina jezdnię z poboczem i zapasem. Kolor trafia przed mipami do tej samej tekstury NMT na wszystkich pasach. Nie dochodzi geometria ani collider. WORKING_VALUE obejmuje szerokości GRF1, pobocze 0,75 m, zapas połowy przekątnej teksela, zanik do 2 m oraz RGB 68/88/45. Woda węższa niż teksel i filtrowanie mipów wymagają kontroli w playerze.

Łatkę integracja.patch nałożono na kopię plików z 34560b196c. Wszystkie 9 plików zgodne po normalizacji EOL (patch.txt). Po Q5-13 zachować wywołanie Add z trwałym ID działki, wykonać Paint po kolorowaniu upraw przed SetPixelData. Uzgodnić z Q5-15 szerokości, jeżeli zmieni profile. Sprawdzić również kolejność z iteratorem publikacji. Integracja z przyszłym kodem Q5-13 UNVERIFIED.

## Wyniki

Roslyn .NET SDK 10.0.404 na kopii źródeł runtime i obu testów w jednym zestawie z referencjami Unity 6000.3.28f1. Zero błędów, dwa ostrzeżenia CS0649 WorldAtmosphere (compile.txt). Nie sprawdza granic asmdef. Cztery wskazane zestawy pytest przez wgpy.cmd dały 77/77 w 70,65 s (pytest.txt).

Dane tylko do odczytu z artifacts/codex-etap3-dane-s25/ktl, codex-ktl-q5-03-s25/ktl i codex-ktl-q5-06-s25/tiles. KtlReader → sekcje 1 i 3 → MiniJson → kopie Rasterize przed i po → porównanie RGB przed uploadem. W obu kopiach Canopy zwraca null, jak przy braku opcjonalnego PNG. 25 zgodnych kafli po 1024². Z dodatkowego przeglądu wyłączono 16 plików odrzuconych przez walidację nagłówka (sample.txt).

|Kafel|Wspólne odcinki po|Teksele z różnicą RGB|
|---|---:|---:|
|077-093|3|38|
|086-099|2|0|
|092-088|12|0|
|092-089|9|91|
|092-090|1|6|
|pozostałe 20|0|0|

Warstwa przed zmianą nie istniała. Po zmianie 27 odcinków przed maskowaniem, 135 zmienionych tekseli względem bazy. To niewielkie pokrycie. Nie dowodzi widoczności z drogi.

KtlMarginTests i KtlMarginPlayTests wraz z .meta dodano w EditMode i PlayMode. Kopie logiki testów wykonane w .NET z przekierowaniem refleksji na kopię kodu (edge.txt). Podział ukośnego boku daje 2 rozłączne fragmenty, to samo ID i cięcie bbox dają 0. Syntetyczne pierścienie rozdzielone miedzą zachowują kolor na drodze, wodzie i brzegu.

## Dalej

Lider powinien połączyć z maską Q5-13 i sprawdzić liczbę sąsiedztw na 109-078, 082-085, 087-063 i 080-080. Tych kafli nie było w próbkach. Q5-19 wykonuje testy Unity, pomiary i PNG przed/po według codex-ktl-odbior-unity-s25/retest/final, photos/cameras.txt i seams KtlReview bez zmiany kamery, celu ani FOV. Win64 D3D11 High 1280×720 clear i overcast, osobno kadr z drogi. Widoczność, wydajność i render UNVERIFIED. Bez Unity, build_world i zmian wspólnych danych.
