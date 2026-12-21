# Q5-06 GRF1 — odbiór otwarty

Gałąź codex-ktl-q5-06-s25 z faf45cbf6a nie zawiera KtlRoot ani KtlSurfaces. Łatka profiles.patch przeszła git apply --cached na pliku 36d11241af w izolowanym indeksie. Nie kompilowano C# ani nie uruchamiano Unity. Nie zmieniono archiwum. Generator i adapter są eksperymentem dla sześciu kafli, bez automatycznego włączenia w eksporcie seryjnym.

## Pomiary EPSG:2180

- Obejrzano źródłowe detail-2 i detail-3 High clear i overcast (ref.jpg, refs.jpg). Widać kliny. Fabryka kończy każdy segment prostopadle do jego własnej osi. Na zakrętach końce rozchodzą się także wewnątrz kafla. Nowy przekrój jest wspólny dla dwóch ramion. Oś i brzegi asfaltu dostają wspólną wysokość z prześwitem, pobocze schodzi do próbkowanego NMT. Parametry i metoda wyznaczania profilu WORKING_VALUE.
- joins.csv obejmuje dokładny zbiór 20 pozycji audit.txt. Przed zmianą modelowana odległość pozioma między odpowiadającymi końcami pobocza przy 760602,20 / 576767 wynosiła 7,62 cm, maksimum 30,87 cm. Po zmianie 20/20 × 5 zgodnych punktów XYZ, 288488 trójkątów o dodatniej orientacji. Sprawdzono odczyt różnicowy wszystkich wierszy. geometry.png przedstawia obie strony dwóch styków bez terenu. Nadal widoczne załamania osi. Przebijanie NMT UNVERIFIED.
- edge-2.csv przy 761620 / 578815 to pomiary ±5 cm od granicy. KTL 118,175 m i NMT 118,043 m. Po zmianie offline droga od północy 118,0438 m, od południa brak drogi. NMT interpolowany odpowiednio 118,05 i 118,04 m. Nie znamy wyniku PhysX dla pasów NMT.
- wheels.csv to przecięcia pionowe z siatką, każda oś osobno po dwusiecznej ±1 m co 5 cm (WORKING_VALUE), rozstaw z tractor_4x2_generic.vehicle.json. 6560/6560 trafień, największa zmiana między próbkami 1,13 cm. Bez zawieszenia, obciążeń, NMT i dynamiki.
- budgets.log 77/77. Sześć plików 5403700 → 6376030 B. Największy 1715466 B. Koszt parsowania JSON i pamięć Unity UNVERIFIED. Opcjonalne profiles_delta_cm w GRF1, bez zmiany wersji w tej próbce. Stare kafle pozostają na starej ścieżce. Nie mieszać zestawów. Do produkcji potrzebne wersjonowanie oraz kontekst sąsiadów z każdej strony. Przy braku sąsiada próbka NMT jest ograniczana do kafla. Węzły stopnia ≥3 pozostają na dotychczasowym rozwiązaniu.

## Odtworzenie i odbiór lidera

Z katalogu repo, wgpy z lz4 i matplotlib. Lokalnie lz4 zainstalowano do ignorowanego deps.

    $a='artifacts/codex-ktl-q5-06-s25'
    $env:PYTHONPATH="$pwd/tools/worldgen;$pwd/$a/deps"
    scripts\cli-jobs\wgpy.cmd "$a/audit.py" F:/kamion-archiwum/ktl-podlasie ../../../artifacts/codex-ktl-odbior-unity-s25/retest/audit.txt

Po integracji fabryki 36d11241af i pasów NMT lider wykonuje git apply --check artifacts/codex-ktl-q5-06-s25/profiles.patch i git apply artifacts/codex-ktl-q5-06-s25/profiles.patch. W osobnej kopii wejścia odbioru podmienić sześć plików i odpowiadające rekordy manifestu z tiles (manifest próbki zawiera tylko sześć wpisów). Sprawdzić PHONE_RUN i zająć heavy. Ponowić KtlReview z obu stron przed i po, High clear/overcast, edge-2/3 CSV, przejazd fizyczny w obu kierunkach z logiem kontaktu wszystkich osi. Zwolnić heavy. Do tego czasu brak zgody na odbiór.
