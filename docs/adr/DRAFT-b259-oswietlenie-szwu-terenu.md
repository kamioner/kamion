# B-259 — normalne na granicy kafli terenu

Status: propozycja, zweryfikowana offline. Powiązane ADR 0012, 0209, 0214 i 0275 oraz B-260.

Zgodność próbki NMT na szwie nie gwarantuje zgodnego oświetlenia siatki. Każdy kafel różniczkuje
własne rzędne jednostronnie na brzegu. `TerrainBand` robi to ponownie po imporcie GLB.

1. Partia pobiera z końcowej siatki 1 m pas krawędzi i pierwszy pas wewnętrzny każdego kafla.
   Plan paruje pełne brzegi o tych samych współrzędnych EPSG:2180. Średnia gradientów
   z obu stron daje centralną różnicę w poprzek wspólnego brzegu przy zgodnych wysokościach.
   Przy różnicy wysokości średnia liczona jest z lokalnych pochodnych każdego brzegu,
   więc sam uskok wysokości nie staje się nachyleniem normalnej.
2. Wspólny profil korzysta z kotew najrzadszej siatki, obecnie co 8 m. Gęstsze siatki
   interpolują składowe i normalizują wynik. Odpowiadające sobie węzły dostają te same
   normalne, a przy różnych LOD pozostaje błąd interpolacji i kwantyzacji. Narożnik
   uśrednia lokalny gradient każdego kafla raz w każdej grupie połączonej gładkimi brzegami.
3. Całą krawędź można oznaczyć jako autorski załom przez plik
   `{"authored_overrides":[{"kind":"terrain_crease","tiles":["kafel-a","kafel-b"]}]}`.
   Plan wykrywa nieistniejące krawędzie oraz przypadek, w którym gładkie krawędzie
   połączyłyby obie strony załomu ponownie przy tym samym narożniku. Taki załom wymaga
   zapisania jego dalszego przebiegu również na sąsiedniej krawędzi.
4. GLB zapisuje maskę boków chunku objętych uzgodnieniem. Importer `TerrainBand` na tych
   bokach pobiera normalne z regularnej siatki GLB, również przy włączonym pasie drogowym,
   a w pozostałych miejscach oblicza je z wysokości według ADR 0012. Maska przypisana
   jest do węzła terenu i wynika z planu partii. Brak planu daje dotychczasowe GLB.
5. Plan zapisuje skróty zrzutów wejściowych. Zmienione próbki wymagają ponownego zebrania
   całej partii. Manifest zapisuje skrót planu. Przy łączeniu z B-260 zrzut i aplikacja
   oświetlenia używają siatki po uzgodnieniu wysokości.

Pozycje, indeksy i kolizja wynikają z dotychczasowej siatki. Pilot zmierzył profile normalnych
na archiwalnym szwie `knyszyn-w` / `knyszyn`. Odbiór w Unity i kontrola materiału w warunkach
High clear oraz overcast następują po publikacji #12.
