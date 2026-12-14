# Dojlidy Górne · DO POPRAWY

Kafel samodzielny przeszedł generację, eksport, import i render High. Odbiór jazdy przez szwy pozostaje otwarty. W route_links.json nie ma identyfikatora bialystok-dojlidy-gorne. Przejazd w playerze, wysokości powierzchni GLB po obu stronach i FPS są UNVERIFIED.

## Co ma zrobić codex-bialystok-integ2-s25

1. Zweryfikować katalog i menu, uzupełnić brakującą Kolonię, odtworzyć graf streamingu i route_links dla połączeń wynikających z tras. W playerze Win64 przejechać z Izabelina przez Mickiewicza (977514049) do Solniczek przez Białostocką (256316807). Sprawdzić także Olmoncką, Dojlidy Górne do Kolonii i Wiejską do Zabłudowskiej. Na Olmonckiej w samodzielnej scenie zapora przecina jezdnię. Sprawdzić jej wyłączenie po doładowaniu sąsiada, ciągłość kolizji i brak skoku zestawu. Nie usuwać zapory na ślepo.
2. [Szwy offline](seams.md) · 30 dróg, N 7, E 5, S 13, W 5. Zero FAIL i UWAGA, trzy przejścia przekroju 538815014, 926385511, 208415200. Na trasie różnice XY i Z terenu 0 m, wysokości W 156,71 m i S 155,95 m. Sprawdzić flagi obstacle_in_lane na lokalnych E/N (−1023,94, −2,44) i (926,25, −1023,93), obie what=none. Ponadto 13 lane_blind_end poza trasą, 2/18 P-23 poza nawierzchnią według generatora, 17 węzłów poza główną składową (Bajeczna, Tymiankowa). Brak potwierdzenia fizycznej przeszkody na podstawie samych flag.
3. [GIS](tests.log) · 113 PASS, 4 FAIL. Wszystkie cztery zestawy budżetowe zielone. Do synchronizacji tabela szwów miasta, wpis dw676-suprasl-02, katalog Kolonii i precyzja N 590359,682 wobec 590359,7. Test planu 0278 z nazwą Dojlid Górnych czyta Kolonię przez CURRENT_REGION_IDS. Nie zmieniano wspólnych plików integracji.

## Wyniki i dowody

[Region](region.log) · staging 15 wejść, graf 376/395, 1581 budynków, zgodnie z ADR 0370. [Build przed](world2.log) 2206,5 s → [po](world-po.log) 2275,8 s. [Eksport](export.log) 739 → 739 punktów, 1476 m, 21 węzłów. W obu przebiegach 0 flag na trasie i 0 ścian terenu powyżej 0,15 m. [Import przed](import-ok.txt) i [po](import-po.txt) · 64 chunki, 19 w korytarzu, Low 142,5 MB, High 322,4 MB bez zmiany. Po wyczerpaniu C użyto prywatnego stagingu D:/odbior-bialystok-dojlidy-gorne-s25/stage. Sceny i pełne PNG są tam w game/Assets/_Generated/World oraz artifacts/{przed,po}-{clear,overcast}. Slot heavy zwolniony.

[Visual QA](vqa.txt) · Unity Editor Win64 High 1600×900, 4 × 56 PNG. Oględziny plansz. Wiersze poniżej to Mickiewicza O01, Olmoncka O23, Dojlidy Górne O14, Białostocka O32, Brzoskwiniowa O08. Kolumny pokazują ortofoto GUGiK, render przed i po. Różne perspektywy, porównanie układu i otoczenia. [Pakiet źródłowy](../../research/refs-bialystok-dojlidy-gorne/README.md).

![High clear](refs-clear.jpg)
![High overcast](refs-overcast.jpg)

Skorygowano wyłącznie dwie kamery w control_cameras_place.authored.json. Olmoncka i północny wlot były [7,78 i 6,84 m od osi](kamery.txt). Po rzutowaniu na odcinki grafu zniknął fragment dachu i widać całą jezdnię. O01 pokazuje pas lasu i równoległą ścieżkę, O08 zachowuje układ skrzyżowania. O14 i O32 mają uboższą zabudowę w kierunku granicy niż na ortofoto. Powtórzyć po dołączeniu sąsiadów. Bez zmian geometrii.

[Przed clear](przed-clear.jpg) · [overcast](przed-overcast.jpg) · [po clear](po-clear.jpg) · [overcast](po-overcast.jpg). Pozostałe kamery na planszach z końcówką -extra. Poniżej ortofoto i osie sprzed korekty, © OpenStreetMap contributors ODbL, GUGiK ORTO. Czerwone punkty i żółte kreski oznaczają pozycje i kierunki kamer.

![O01–08](pary-1.png)
![O09–16](pary-2.png)
![O17–24](pary-3.png)
![O25–32](pary-4.png)
