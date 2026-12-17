# D107 • Win64 • codex-odbior-g51-g53-s25

**45/72 PASS, 423/423 Passed, 0 FAIL, 27 UNVERIFIED.** Unity 6000.3.28f1. Baza d1fe9f5840bd6fe2ffa7b4cb178e3d5f2aac909e. Odczyt main d5b9d5e7ae85971a70828c4b6dd2246c58ce3c84 również 45 kompletów. Wzrost z 31 na cbbb5bf732 do 45. [Audyt](audit.tsv) z triage54 obejmuje 180 obecnych i 108 brakujących ścieżek. Po Unity bez zmian. Poprzednie odbiory cli.status zakończone. Po odjętych wcześniej 32 i 40 klasach g45–47 i g48–50 brak dalszych trafień w XML odbiorów.

## Do integracji i kolejnego odbioru

B-1614, B-2114, B-2202, B-2208, B-2211, B-2213, B-2215, B-2314, B-2405, B-2406, B-2412, B-2502, B-2505, B-2508, B-2510, B-2515, B-2605, B-2607, B-2609, B-2701, B-2702, B-2703, B-2715, B-2802, B-2803, B-2901, B-2911.

Brak implementacji, testu i obu .meta dla każdej z tych kart. Nazwa testu pochodzi ze ścieżki, przestrzeń nazw UNVERIFIED. Lider po integracji powinien odtworzyć audyt i ponowić pełny odbiór D107.

## Porównanie z [g48–50](../codex-odbior-g48-g50-s25/WYNIKI.md)

|Tryb bez filtrów|Razem|Passed|Failed|Skipped|Inconclusive|Exit|
|---|---:|---:|---:|---:|---:|---:|
|[EditMode](EditMode.xml)|4086 → 4509|3925 → 4348|0|161|0|0|
|[PlayMode](PlayMode.xml)|737 → 737|694 → 694|0|42|1|2|

Porównanie pełnych nazw i wyników przypadków wykazało tylko 423 dodatkowe Passed w EditMode. Wszystkie pominięcia, w tym WorldC, bez zmian. PlayMode ponownie exit 2 przy Game.Tests.G9SignalClearanceTests.WorldC_LaneClearance Inconclusive (bez importu świata). AirRecovery(True) Passed, wcześniejszy błąd CSV nie powrócił. Brak wykazanych regresji kart. [GIS](budget.txt) exit 0 przez wgpy.cmd, cztery zestawy 77/77 jak poprzednio.

|Log|SHA startu|Exit|
|---|---|---:|
|[Compile.log](Compile.log)|4d054cbe36114cd7e68a7678a3cab2dd259c6b8c|0|
|[przed-clear.log](przed-clear.log)|57043062bec527dfda7cf7b9c7ad678d05248857|0|
|[przed-overcast.log](przed-overcast.log)|d95916358c338118262222235c88c247e4032d76|0|
|[truck.log](truck.log)|b83fd03f44c9ad37594e4d3a6d9a6a940ec18d43|0|
|[EditMode.log](EditMode.log)|326474e5e617daeb2fe2c72e77e4b23e88daa0ac|0|
|[PlayMode.log](PlayMode.log)|175561c8ac32a21b0d0c1b8a4a23d7e027015216|2|
|[po-clear.log](po-clear.log)|9fae9970e5c5a9fce3daea95d8c06e276b442bb0|0|
|[po-overcast.log](po-overcast.log)|ad22eb4724949c5468439f4150462754455e1a04|0|

## DrivingLab PC High 960×540

Obejrzano 236 PNG na arkuszach clear [przed](przed-clear.png) i [po](po-clear.png) oraz overcast [przed](przed-overcast.png) i [po](po-overcast.png). Po przygotowaniu modelu przez TruckAssetBuilder jak w g48–50 widać ciągnik przy naczepie oraz deskę, kierownicę i lusterka. Wnętrze ciemne przy zachmurzeniu. Czytelność drobnych oznaczeń UNVERIFIED. Różnica wynika z przygotowania zasobu. Bez oceny buildu #12.

Zmiany w STATUS.md i artifacts/codex-odbior-g51-g53-s25. 12 nowych .meta zachowano w meta/. Logi, XML i obrazy w centralnym katalogu dowodów. Slot heavy zwolniony. Bez zmian gry, scalania i push.

## [Wyniki kart](table.md)

|Karta|Pliki|Klasa|Przypadki XML|Passed|Wynik|
|---|---|---|---:|---:|---|
|B-1614|0/4|B1614Tests (brak źródła)|0|0|UNVERIFIED|
|B-2114|0/4|B2114Tests (brak źródła)|0|0|UNVERIFIED|
|B-2202|0/4|B2202Tests (brak źródła)|0|0|UNVERIFIED|
|B-2208|0/4|B2208Tests (brak źródła)|0|0|UNVERIFIED|
|B-2211|0/4|B2211Tests (brak źródła)|0|0|UNVERIFIED|
|B-2213|0/4|B2213Tests (brak źródła)|0|0|UNVERIFIED|
|B-2215|0/4|B2215Tests (brak źródła)|0|0|UNVERIFIED|
|B-2314|0/4|B2314Tests (brak źródła)|0|0|UNVERIFIED|
|B-2405|0/4|B2405Tests (brak źródła)|0|0|UNVERIFIED|
|B-2406|0/4|B2406Tests (brak źródła)|0|0|UNVERIFIED|
|B-2412|0/4|B2412Tests (brak źródła)|0|0|UNVERIFIED|
|B-2502|0/4|B2502Tests (brak źródła)|0|0|UNVERIFIED|
|B-2505|0/4|B2505Tests (brak źródła)|0|0|UNVERIFIED|
|B-2507|4/4|Game.Tests.EditMode.B2507Tests|1|1|PASS|
|B-2508|0/4|B2508Tests (brak źródła)|0|0|UNVERIFIED|
|B-2509|4/4|Game.Tests.EditMode.B2509Tests|16|16|PASS|
|B-2510|0/4|B2510Tests (brak źródła)|0|0|UNVERIFIED|
|B-2511|4/4|Game.Tests.EditMode.B2511Tests|6|6|PASS|
|B-2512|4/4|Game.Tests.EditMode.B2512Tests|14|14|PASS|
|B-2513|4/4|B2513Tests|14|14|PASS|
|B-2514|4/4|Game.Tests.EditMode.B2514Tests|14|14|PASS|
|B-2515|0/4|B2515Tests (brak źródła)|0|0|UNVERIFIED|
|B-2605|0/4|B2605Tests (brak źródła)|0|0|UNVERIFIED|
|B-2607|0/4|B2607Tests (brak źródła)|0|0|UNVERIFIED|
|B-2609|0/4|B2609Tests (brak źródła)|0|0|UNVERIFIED|
|B-2614|4/4|Game.Tests.EditMode.B2614Tests|6|6|PASS|
|B-2615|4/4|B2615Tests|15|15|PASS|
|B-2701|0/4|B2701Tests (brak źródła)|0|0|UNVERIFIED|
|B-2702|0/4|B2702Tests (brak źródła)|0|0|UNVERIFIED|
|B-2703|0/4|B2703Tests (brak źródła)|0|0|UNVERIFIED|
|B-2704|4/4|Game.Tests.EditMode.B2704Tests|14|14|PASS|
|B-2705|4/4|Game.Tests.EditMode.B2705Tests|18|18|PASS|
|B-2706|4/4|Game.Tests.EditMode.B2706Tests|6|6|PASS|
|B-2707|4/4|Game.Tests.EditMode.B2707Tests|5|5|PASS|
|B-2708|4/4|Game.Tests.EditMode.B2708Tests|18|18|PASS|
|B-2709|4/4|B2709Tests|12|12|PASS|
|B-2710|4/4|Game.Tests.EditMode.B2710Tests|5|5|PASS|
|B-2711|4/4|B2711Tests|9|9|PASS|
|B-2712|4/4|Game.Tests.EditMode.B2712Tests|4|4|PASS|
|B-2713|4/4|Game.Tests.EditMode.B2713Tests|15|15|PASS|
|B-2714|4/4|Game.Tests.EditMode.B2714Tests|15|15|PASS|
|B-2715|0/4|B2715Tests (brak źródła)|0|0|UNVERIFIED|
|B-2801|4/4|Game.Tests.EditMode.B2801Tests|5|5|PASS|
|B-2802|0/4|B2802Tests (brak źródła)|0|0|UNVERIFIED|
|B-2803|0/4|B2803Tests (brak źródła)|0|0|UNVERIFIED|
|B-2804|4/4|Game.Tests.EditMode.B2804Tests|12|12|PASS|
|B-2805|4/4|Game.Tests.EditMode.B2805Tests|15|15|PASS|
|B-2806|4/4|Game.Tests.EditMode.B2806Tests|1|1|PASS|
|B-2807|4/4|Game.Tests.EditMode.B2807Tests|1|1|PASS|
|B-2808|4/4|B2808Tests|4|4|PASS|
|B-2809|4/4|B2809Tests|14|14|PASS|
|B-2810|4/4|Game.Tests.EditMode.B2810Tests|3|3|PASS|
|B-2811|4/4|Game.Tests.EditMode.B2811Tests|6|6|PASS|
|B-2812|4/4|Game.Tests.EditMode.B2812Tests|13|13|PASS|
|B-2813|4/4|Game.Tests.EditMode.B2813Tests|11|11|PASS|
|B-2814|4/4|Game.Tests.EditMode.B2814Tests|9|9|PASS|
|B-2815|4/4|Game.Tests.EditMode.B2815Tests|14|14|PASS|
|B-2901|0/4|B2901Tests (brak źródła)|0|0|UNVERIFIED|
|B-2902|4/4|Game.Tests.EditMode.B2902Tests|4|4|PASS|
|B-2903|4/4|Game.Tests.EditMode.B2903Tests|13|13|PASS|
|B-2904|4/4|Game.Tests.EditMode.B2904Tests|12|12|PASS|
|B-2905|4/4|Game.Tests.EditMode.B2905Tests|13|13|PASS|
|B-2906|4/4|Game.Tests.EditMode.B2906Tests|4|4|PASS|
|B-2907|4/4|Game.Tests.EditMode.B2907Tests|14|14|PASS|
|B-2908|4/4|Game.Tests.EditMode.B2908Tests|13|13|PASS|
|B-2909|4/4|B2909Tests|5|5|PASS|
|B-2910|4/4|Game.Tests.EditMode.B2910Tests|6|6|PASS|
|B-2911|0/4|B2911Tests (brak źródła)|0|0|UNVERIFIED|
|B-2912|4/4|Game.Tests.EditMode.B2912Tests|5|5|PASS|
|B-2913|4/4|Game.Tests.EditMode.B2913Tests|10|10|PASS|
|B-2914|4/4|Game.Tests.EditMode.B2914Tests|5|5|PASS|
|B-2915|4/4|Game.Tests.B2915Tests|4|4|PASS|

