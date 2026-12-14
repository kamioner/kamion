# Białystok • próby HGV • codex-bialystok-laczniki-s25

Przed pracą 49 par UNVERIFIED bez kierunków w CSV kandydatów. Po pracy 49 par i 98 prób w osobnym route_links.bialystok-hgv.test.csv. Wszystkie pozostają UNVERIFIED. Bez aktywacji YAML i runtime.
Etap 1 obejmuje 24 pary od aktywnych sąsiadów, etap 2 obejmuje 25 par kandydatów. Po jednej ścieżce na kierunek. To lista do kontroli, nie komplet przejść na każdym boku.

Każdy wiersz prowadzi od start przez approach i exit do seam, potem przez entry i departure do end. Współrzędne w metrach EPSG:2180, identyfikatory krawędzi lokalne dla kafla. Punkt i droga OSM na styku zgodne dokładnie. Na Izabelinie przy przejeździe z Dojlid koniec wypada na wschodnim brzegu, w powrocie tam jest start. Próbę rozpocząć i zakończyć wewnątrz odcinków przed zaporami.
Graf nawigacji uwzględnia zamknięcia, jednokierunkowość i relacje no/only. Pominięto m.in. klasę 0, w222579337, ograniczony dostęp, limity wymiarów i masy, warunki czasowe oraz drogi objęte nierozwiązanymi relacjami lub via-way. Brak zakazu w danych OSM nie potwierdza legalności w terenie. Źródło grafów i relacji © OpenStreetMap contributors, ODbL 1.0.
Dowód tests.log obejmuje 2 testy offline oraz 77 budżetowych. Bez Unity, jazdy, PNG i VQA. CSV nie jest plikiem tras playera. Lider powinien przygotować izolowaną konfigurację połączonych scen, sprawdzić pasy, promienie, zapory, podłoże, kolizje i streaming w obu kierunkach oraz High clear/overcast przed aktywacją. Uwzględnić UWAGA z pkt 3 integ3.

## Kolejka do playera

|Etap|A|B|OSM A → B|OSM B → A|
|---|---|---|---|---|
|1|bialystok-maczka|bialystok-antoniuk|266056508|178877564|
|1|dw669-bacieczki|bialystok-antoniuk|240472125|236473211|
|1|bialystok-knyszynska|bialystok-bacieczki-dobrzyniewo|1393121148|1393121148|
|1|bialystok-kleeberga|bialystok-bacieczki-polnoc|1328387309|1328387309|
|1|bialystok-wygoda|bialystok-bagnowka|249688956|249688956|
|1|dw669-starosielce|bialystok-bema|234926679|26360548|
|1|dw669-wiadukt|bialystok-bema|249695623|665678895|
|1|bialystok-bojary|bialystok-pieczurki|231618914|606396450|
|1|bialystok-bojary|bialystok-sienkiewicza|1074867098|1074867098|
|1|bialystok-dojlidy|bialystok-dojlidy-izabelin|977514050|977514050|
|1|bialystok-dojlidy|bialystok-dojlidy-kolonia|236885860|275244659|
|1|bialystok-industrial-c|bialystok-sienkiewicza|999223604|999223599|
|1|bialystok-krywlany|bialystok-krywlany-olmonty|425374106|425374106|
|1|bialystok-krywlany|bialystok-piaski|86040772|303977282|
|1|dw678-01|bialystok-krywlany-olmonty|210218198|210218198|
|1|bialystok-maczka|bialystok-zawady-zachod|145631564|145631564|
|1|bialystok-mickiewicza|bialystok-piaski|44838273|249649188|
|1|bialystok-mickiewicza|bialystok-skorupy|186159189|186159189|
|1|bialystok-porosly|bialystok-starosielce-zachod|793201202|793201202|
|1|dw669-paderewskiego|bialystok-starosielce-klepacze|217592903|217592903|
|1|dw669-starosielce|bialystok-starosielce-zachod|37732620|37732620|
|1|bialystok-wygoda|dw676-suprasl-01|1174569458|264218019|
|1|dk8-wasilkow-01|bialystok-zawady-zachod|268470353|268470353|
|1|dk8-wasilkow-01|dw676-suprasl-01|207984398|207984398|
|2|bialystok-antoniuk|bialystok-bema|266053349|266053344|
|2|bialystok-antoniuk|bialystok-sienkiewicza|54216584|691831068|
|2|bialystok-bacieczki-dobrzyniewo|bialystok-bacieczki-polnoc|260806576|260806576|
|2|bialystok-bacieczki-lence|bialystok-bacieczki-polnoc|208195563|208195563|
|2|bialystok-bacieczki-polnoc|bialystok-zawady-zachod|1363868385|1363868385|
|2|bialystok-bagnowka|bialystok-bagnowka-sowlany|562320753|562320753|
|2|bialystok-bagnowka|bialystok-pieczurki|208050479|208050479|
|2|bialystok-bagnowka|dw676-suprasl-02|29315420|29315420|
|2|bialystok-bagnowka-sowlany|bialystok-pieczurki-grabowka|81710303|81710303|
|2|bialystok-bagnowka-sowlany|dw676-suprasl-03|305071598|305071598|
|2|bialystok-bema|bialystok-piaski|249649182|26360562|
|2|bialystok-dojlidy-gorne|bialystok-dojlidy-izabelin|208415200|208415200|
|2|bialystok-dojlidy-gorne|bialystok-dojlidy-kolonia|208272039|208272039|
|2|bialystok-dojlidy-gorne|bialystok-dojlidy-solniczki|462217538|462217538|
|2|bialystok-dojlidy-gorne|bialystok-dojlidy-zabludowska|197348494|197348494|
|2|bialystok-dojlidy-izabelin|bialystok-krywlany-olmonty|208413700|208413700|
|2|bialystok-dojlidy-kolonia|bialystok-dojlidy-stoczni|347897304|347897304|
|2|bialystok-dojlidy-kolonia|bialystok-skorupy|253839997|253839997|
|2|bialystok-dojlidy-stoczni|bialystok-dojlidy-zabludowska|348512126|348512126|
|2|bialystok-piaski|bialystok-sienkiewicza|28804995|261468665|
|2|bialystok-pieczurki|bialystok-pieczurki-grabowka|169423369|169423369|
|2|bialystok-pieczurki|bialystok-skorupy|1120729062|263729776|
|2|bialystok-starosielce-klepacze|bialystok-starosielce-zachod|243561412|243561412|
|2|dw676-suprasl-01|dw676-suprasl-02|207883142|207883142|
|2|dw676-suprasl-02|dw676-suprasl-03|518601635|674080046|
