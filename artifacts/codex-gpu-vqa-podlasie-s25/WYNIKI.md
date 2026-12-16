# Podlasie · odbiór kamer High · 15–16 grudnia 2026

**Do poprawy.** [Galeria z filtrem](index.html) · [Tabela usterek i braków](usterki.csv) · [Pomiary](detekcja.csv) · [Zakres](zakres.csv) · [GPU](gpu.csv) · [Wyciąg Unity](unity.txt) · [Testy](testy.txt)

Najpierw poprawić 093-058. Osiem kamer poza światem dało 16 pustych PNG. Na czterech kolejnych kaflach widoczne jest szare tło pod jezdnią. Pilnie odtworzyć też szew 065-084 z aktywnym sąsiadem. [Most](detail67.jpg) · [S8](podlaskie-068-087/01.jpg) · [Puste kadry](podlaskie-093-058/01.jpg) · [Zapory](zapory.jpg)

## Zakres i wynik

Gałąź codex-gpu-vqa-podlasie-s25, baza 9f757cb36. Zakres ustaliłem według plików control_cameras_place.authored.json w tej gałęzi. Magazyn czytany przez podaną ścieżkę artifacts/produkty-podlasie. PowerShell widział katalog bez LinkType, więc fizycznego dysku F nie potwierdziłem. Produkty pochodziły z Data lub stage/Data. Na 104-088 manifest pochodził z qa. Bez budowania świata i bez zmian danych wejściowych.

| Miara | Przed | Po |
|---|---:|---:|
| Kafle z kompletem obu pogód | 0 | 125 / 134 |
| Pary kamer | 0 | 728 / 779 |
| PNG 1920×1080 | 0 | 1456 / 1558 |
| Plansze clear, overcast i orto | 0 | 190 |

Przed oznacza początek tej sesji. Po oznacza stan dowodów, bez zmian wizualnych w grze. 95 kafli z manifestem w gałęzi, 30 dodatkowych z manifestem w magazynie. Dla 125 zakończonych importów log zawiera zero niezgodności SHA w kontroli importera. Kamerę dopasowano po ID z normalizacją podkreślników i wielkości liter. Zgodność całych transformacji z intencją autora pozostaje UNVERIFIED.

**Brak 51 kamer, czyli 102 PNG.** W magazynie brak GLB dla 064-098 (8), 065-099 (6), 093-136 (6), 097-068 (3), 097-122 (4), 102-079 (5), 106-132 (6), 113-087 (8), 115-077 (5). Ponadto 083-130, 093-065 i 099-072 mają manifest w gałęzi bez pliku kamer place. Nie dopisywałem sztucznych kamer.

Tabela obejmuje 75 obserwacji w 73 wyrenderowanych kamerach i 51 braków. P0 oznacza całkowicie nieważny odbiór kafla, P1 wymaga ponownego ujęcia lub kontroli geometrii, P2 wymaga potwierdzenia w kontekście. Priorytety są oceną QA. Brak wpisu nie gwarantuje braku wad.

## Karty dla danych

- **D1 · 10 kamer.** Na 093-058 pos_en zawiera EPSG:2180. Dla north zapisano (763229, 511150) przy origin (763659, 510207), co daje lokalne (−430, 943). Wygenerowane pos powiela wartości globalne. W obu pogodach wszystkie osiem kamer ma objects=0. Poprawić źródło authored i przeliczyć wysokość. Dopiero wtedy powtórzyć odbiór. Dla orto na planszach użyłem współrzędnych globalnych bez drugiego dodania kotwicy. Na 106-093 dk19-w i dk19-dw685 wychodzą poza ±1024 m. Sprawdzić również układ odniesienia dk19-merge.
- **D2 · 8 kamer.** Na 092-059 p092059-zach-0-0 widać zamknięte wnętrze. W innych kadrach cel zasłania pojazd, znak albo las. Odtworzyć bez pojazdu testowego, sprawdzić notatkę autora i pozycję lokalną. Przesunięcia zapisać jawnie jako authored_overrides.
- **D3 · 51 kamer.** Uzupełnić produkty wymienione powyżej, potwierdzić parę manifest–GLB i wyrenderować obie pogody. Dla trzech manifestów bez kamer najpierw ustalić plik authored.

## Karty dla generatora i Unity

- **G1 · 15 kamer.** Widok od spodu lub zbyt nisko. Sześć przypadków z jednolitym szarym dołem w obu pogodach to 067-086 s8-e i s8-return, 068-087 s8-in, 097-119 p097119-dryga, 101-079 s19-south i s19-north. Porównać Z z wysokością właściwego pasa na estakadzie, NMT i eye_m. Po ustawieniu oka na właściwym poziomie ponownie sprawdzić, czy pozostają dziury i pozornie wiszące bariery. Sama fotografia nie rozstrzyga przyczyny. [Porównania](check0.jpg) · [DK64 i S19](check1.jpg) · [S19](check2.jpg)
- **G2 · 3 kamery.** Na 065-084 s8-west widoczny koniec pomostu i klin nasypu. Na 071-088 dk66nin i 076-124 grajewo076124-3-0 grunt wchodzi w jezdnię. Porównać obie strony szwu przy Ready, ciągłość pasa, nasypu i krawędzi pomostu. [Przykłady](check0.jpg)
- **G3 · 37 kamer.** Zapory i znaki, m.in. 101-102 north, 115-079 dw685-115079-n, 089-112 p089112-aleja. Na 115-078 h115078-north znak wypełnia ujęcie. Sprawdzić dopasowanie portali i wyłączenie renderera oraz kolizji po przyjęciu sąsiada. Część zamknięć jest oczekiwana dla nieaktywnego sąsiada. Nie usuwać zbiorczo. [Zestawienie](zapory.jpg)
- **G4 · 2 kamery.** 094-098 kosc-0 ma prostokątną zmianę tonu prawego pasa. Sprawdzić maskę i intencjonalne łaty. 104-088 dk19-19-n ma jednolicie białą ścianę po prawej. Zweryfikować przypisanie materiału i LOD. Nie potwierdziłem białego decala na pasie ani braku materiału. [Asfalt](detail384.jpg) · [Elewacja](detail596.jpg)
- **Diagnostyka edytora.** W trzech przebiegach z renderami wystąpiło 718 wpisów IndexOutOfRangeException z PlotViewCull.OnBegin, linia 74. Sprawdzić długość m_Off po zmianie renderers podczas budowy sceny. Ostatnie zamknięcie raportuje 132 alokacje Persistent. W pierwszej inicjalizacji wystąpił błąd ścieżki RestirCandidateTemporal.urtshader. Wpływ na obrazy UNVERIFIED. Początkowa próba bez budowy scen nie dała PNG. Po dodaniu WorldSceneBuilder i WorldSkyBake wszystkie trzy próbne kafle wyrenderowano ponownie.

## Metoda i granice

Unity 6000.3.28f1 batchmode Win64, GTX 1070, URP_PC_High, High, MSAA 4, renderScale 1. Izolowana kopia w artifacts/q. Slot unity oraz PHONE_RUN przed startem, procesy kolejno na pierwszym planie. Rejestr gpu.csv ma kolumny czas ISO, MiB całej karty, użycie GPU w procentach. 44 736 próbek, 1954–6413 MiB, średnie użycie GPU 2,28%, szczyt 100%. Próg roboczy 6400 MiB zatrzymał proces przy 6413 i 6402 MiB. Po każdym wznowiono od nieukończonego kafla. Bez przekroczenia 7 GB w próbkach. Importy i wypiekanie zajmowały dużą część czasu. Brak ciągłego obciążenia GPU.

Sprawdzone wszystkie PNG, wymiary, identyfikatory, nagłówki stats i różnica obu pogód. Obejrzałem miniatury wszystkich kamer clear oraz wybrane pary z orto, w tym zapory w overcast. Plansze mają północ u góry, turkusowy kierunek i orientacyjny sektor 100 m. Czerń poza kaflem oznacza brak danych. Orto wyłącznie referencyjne. Pomiary łączą wyniki obu pogód przez minimum. Jasne spójne obszary, czerwono-białe pasy, zmiany jasności asfaltu, szczeliny, ciemne krawędzie pod obiektami i płaskie tło służą do selekcji. Próg tlo > 0,92 wskazał 14 kadrów. Progi i geometria sektorów są WORKING_VALUE. Listę usterek zweryfikowałem wizualnie. Słupki, cienie i oznakowanie dają fałszywe alarmy.

Zabudowa jest sprawdzana przez obrysy z buildings.geojson w sektorze i geometrię High. Dla obrysów od 25 m² szukano wierzchołka warstwy buildings w odległości połowy przekątnej prostokąta obrysu + 2 m od centroidu. Progi WORKING_VALUE. [Kontrola](budynki.csv) nie wskazała braków. Sąsiedni budynek może maskować brak, a obiekt widoczny wyłącznie na orto może nie mieć obrysu. Pełna zgodność z orto, kontakt z gruntem i przejazd w playerze pozostają UNVERIFIED. Kamery place nie powtarzają historycznych kamer route-s1998, route-s0056 i route-s2119. Nie przypisuję tym miejscom wyniku po poprawce.

**Lider** — zacząć od D1 i G1, uzupełnić D3, sprawdzić G2/G3 w playerze z aktywnymi sąsiadami. Powtórzyć te same kamery po poprawkach. W repo zmieniono tylko STATUS.md i raport z tabelą. 77 testów przeszło w 91,26 s. Bez push i merge.

