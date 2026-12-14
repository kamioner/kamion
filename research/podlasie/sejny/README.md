# Sejny • szkic kafla

[Mapa i zlecenia](../../../artifacts/research-podlasie-sejny-s25/WYNIKI.md) · [typologia](typologia.csv) · [metryki fotografii](attribution.csv)

## Drogi i ruch ciężki

[Zrzut API OSM](https://api.openstreetmap.org/api/0.6/map.json?bbox=23.31,54.09,23.38,54.13) z 14.12.2026, współrzędne WGS84. Link pobiera stan bieżący. Analiza obejmuje całe obiekty zwrócone dla prostokąta, również poza granicą miasta. © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0. Źródło do symulacji, bez potwierdzenia aktualnej organizacji ruchu.

* W wycinku brak numerowanej DK i pełnej obwodnicy. Od zachodu DW653 prowadzi przez rondo z DW651 (Elektryczna), Konarskiego, rondo 24. Baonu KOP, Zawadzkiego, pl. Świętej Agaty i Piłsudskiego. Przy rondzie z 1 Maja skręca na Powstańców Sejneńskich przez [most](https://www.openstreetmap.org/way/260603924). Dwa kolejne ronda na Wojska Polskiego (ways 1264586318 i 1264586319). Nie utożsamiać mostu z wiaduktem.
* Do mleczarni preferować w grze dojazd od południa DW663 (1 Maja). Od zachodu i północnego zachodu ruch na wschodnią część miasta przechodzi przez centrum. Nie wyznaczono potwierdzonego korytarza tranzytu TIR. Nie kierować ciężkiego tranzytu dalej na wschód przez [way 317748548](https://www.openstreetmap.org/way/317748548), maxweight=7.5 od ok. 54.1055 N, 23.3667 E w stronę 54.1066 N, 23.4093 E. Koniec odcinka poza mapą.
* [Emilii Plater 179703117](https://www.openstreetmap.org/way/179703117) ma hgv=no. Osobny odcinek 261429680 nie ma tego tagu. Brak maxheight w odpowiedzi API. Skrajnia i wyjątki od zakazów UNVERIFIED.
* Stacje OSM (node) przy zachodnim wjeździe 2671385941, na północy 2671866821, na wschodzie 2958986786 i 2958986787. Dostęp dla zestawów, parking TIR i promienie skrętu UNVERIFIED. Parkingi ogólne pokazano na mapie. Poligony industrial (way) 197550833, 260784910, 261658024, 1365990104, 1365990551 to obszary do rozpoznania, bez domniemania istnienia magazynu czy bazy przewoźnika.

## Wskazówki do generatora

Kolumny typ i sub odpowiadają ADR 0238. Tabela jest materiałem wejściowym dla projektanta. Wysokości w metrach są roboczymi wartościami zastępczymi do weryfikacji z BDOT10k i LoD2. Puste storeys oznacza brak danych. Liczności dotyczą tagów w wycinku, bez ekstrapolacji na miasto. Nie wnioskować o konstrukcji bloku z samej liczby pięter. Indywidualne wyjątki zapisać jako authored_overrides.

Zachować oś widokową na dwuwieżową bazylikę (000, 026, 091, 097) i osobną bryłę synagogi (085). Na Piłsudskiego zestawić starsze i nowsze ujęcia (006, 008, 048, 068, 088). Zieleń skweru 001, przejście i barierki 028–029, parkowanie i pobocze 040, 053–054, obrzeża DW663 z linią podwójną i słupami 050–051. Nie przenosić dawnych znaków do bieżącego routingu. Zdjęcia Commons wyłącznie referencyjne, wersje źródłowe lub skalowane przez serwis. Pominąć logotypy i nazwy handlowe w grze.
