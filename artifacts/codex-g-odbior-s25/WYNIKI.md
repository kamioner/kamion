# Odbiór fali 11.12 • codex-g-odbior-s25 • FAIL

Stan main przy wznowieniu 837fc0bbc, Win64 Unity 6000.3.28f1. Jedyna poprawka w śledzonym kodzie to 937f06651 w game/Assets/_Project/Tests/PlayMode/CabMechanismsPlayModeTests.cs. Nie zmieniano runtime ani progów. Pozostałe pliki w commicie to STATUS.md i niniejszy raport. Sloty zwolnione, automatyczne zmiany ustawień cofnięte.

|Etap|EditMode PASS / FAIL / pominięte|PlayMode PASS / FAIL / pominięte|
|---|---|---|
|837fc0bbc po TruckBuild, bez scen|1789 / 6 / 160|270 / 4 / 17|
|przed • C# d4cd9185c na wspólnych scenach|1768 / 7 / 136|270 / 3 / 17|
|po • z poprawką B-181|1811 / 7 / 137|271 / 3 / 17|
|final • po TrailerAssetBuilder|1812 / 6 / 137 z 1955|272 / 2 / 17 z 291|

Baza porównawcza przywracała C# gry i testów sprzed fali, z pustą treścią nowych plików C# na czas pomiaru, bez zmian meta. Dane, sceny i prefaby wspólne. Baza nie izoluje zmian generatora ani historycznych wersji katalogu. Zbiory nazw porażek przed/fail.txt i po/fail.txt identyczne. Brak nowych FAIL po poprawce. GIS 77/77 w 116,94 s (gis.log).

## Zakres PASS oznacza zaliczenie podanej próby Unity

|Pozycja|Wynik|Dowód i ograniczenie|
|---|---|---|
|B-137|UNVERIFIED|Knyszyn-W Kościelna, Polna i pola NW bez widocznej zmiany w obu pogodach. Wspólne GLB nie potwierdzają nowej granicy chodnika. Zakaz zapisu derived i generated wyklucza regenerację w tych katalogach.|
|B-174|PASS|StreetLampOptics 10 → 13 zaliczonych. WorldC z Maczka, dk8-dk19-exit i route-onramp-andersa. Nocą z prawie czarnej jezdni wyłaniają się pasy i oświetlone pobocze, za dnia układ bez widocznej zmiany. Przejazd przez sam szew i liczniki pul UNVERIFIED.|
|B-154|PASS|CargoOfferAvailability 4/4, NavTrip 26 → 27. Tykocin limit_b16_bridge_n_025m zachowuje dojazd i chodniki. Wybór oferty w playerze UNVERIFIED.|
|B-231|PASS|FullMapEta 4 zaliczone, osobno jawny CaptureCorridorAtFixedZoom 1/1. Obejrzane final/map-100m.png i map-1500m.png pokazują Tykocin 39 km i 34 min → 38 km i 32 min bez kolizji z przyciskami. Kleeberga s0159 i s1110 bez widocznego przesunięcia.|
|B-181|FAIL → PASS|Test DrivingLab dodawał 10 ms przed pierwszą ćwiartką. Pierwszy Step uwzględnia już dt, stąd 0,258333325 zamiast 0,25. Usunięto nadmiarowy krok, zachowano asercje LOD i GC. 0 B / 300 aktualizacji w po/test-playmode*.log. Kabina i przód bez widocznej zmiany w spoczynku.|
|B-232|PASS|NavVoicePlayer0328 8 → 14. DrivingLab cab-view-0-fov55-hud bez widocznej zmiany. Odsłuch i VoiceDuck01 w playerze UNVERIFIED.|
|B-177|PASS|MirrorRefreshSchedule 7 → 9. DK65-03 z DK65-04, pose 947.169,992.747,-10.0, WideGlass on. Oba lewe lustra pokazują drogę w obu pogodach. Statyczny kadr nie mierzy chwilowego skoku przy rebase.|
|B-183|PASS|RouteGround 9 → 16. DrivingLab i DK65-07 s0144, overcast z rq_wet=1 daje jaśniejszy refleks na drodze niż zwykłe overcast. Bez wyraźnej różnicy między wersjami przy tej samej pogodzie. Osobny pomiar hamowania w playerze UNVERIFIED.|

## Pozostałe porażki odtworzone na bazie

Pełne nazwy, stosy i asercje zawierają final/EditMode.txt, final/PlayMode.txt i XML. Wspólne dane ograniczają wniosek do porównania wersji kodu.

1. FireStationLeafMaterialTests — dwie referencje o nazwie M_fire_station_thuja_shell nie są tą samą instancją po zmianie jakości. Sprawdzić przywracanie materiału.
2. RegionSelectTests — d67-full ma 54 z 81 pozycji katalogu. Uzgodnić zakres paczki z testem przed zmianą kontraktu.
3. StartClearance CatalogStart s8-06 — start 90 m wobec 94,645 m wymaganych po zamknięciu przy 69,6 m.
4. StartClearance ZoneRule s8-06 — importer skorygowałby ten sam start do 94,645 m. Zsynchronizować eksport katalogu.
5. StartClearance ImportedScene bialystok-maczka — sign_post na 196 m, 106 m od startu. Wychodzi dopiero po imporcie. Priorytetem jest sprawdzenie kolizji przed jazdą.
6. WorldStreamingPolicy — PC Low 881,4 wobec limitu 850. Zweryfikować zestaw korytarza z przypiętym C.
7. Straight080 EmptyCombination — 21,96 s przy wzorcu 20,54 ± 1,027 s.
8. Straight080 Solo — 14,85 s przy 13,60 ± 0,68 s. Oba czasy takie same na bazie. Porównać opory i napęd z runnerem .NET.

Dwie dodatkowe porażki bazowe zamknięte lokalnie. TruckBuild pozostawił prefab naczepy bez ContactShadowCaster. TrailerAxleSyncTests linia 225 wykryła null, DriveHotPathGcTests dostał NullReferenceException. Osobne Game.Editor.Setup.TrailerAssetBuilder.BuildBatch przywróciło komponent i oba testy. Lider powinien uruchamiać ten krok po TruckBuild pod heavy, przed testami i buildem. Prefaby są ignorowane przez Git.

## Dowody i kolejny krok

8/8 IMPORT_RESULT OK, Low i High, materiały High, B31. CC0 80 plików bez błędów. pbr.log to stan początkowy. Po build-pbr.log kontrola High wykazała 245 plików i 0 braków w produkowanych zestawach. Pominięte dwa pliki asphalt_detail_photo z powodu braku zdjęcia. Nie regenerowano świata.
VQA PC High clear i overcast, dodatkowo night dla C oraz wet dla DrivingLab i DK65-07. 17/17 wywołań w każdej fazie. Obejrzano wszystkie 80 PNG na planszach grid0,20,40,60.jpg, parami od lewej przed i po. pary.csv podaje kolejność, 16/40 identycznych SHA-256. Dwa dodatkowe PNG mapy obejrzano osobno. VQA wykonano przed osobną przebudową naczepy. Brak odbioru dynamicznego w playerze i pomiarów FPS.
Lider po sprawdzeniu PHONE_RUN i zajęciu heavy powinien odtworzyć przeszkodę poleceniem pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 -Filter Game.Tests.StartClearanceTests i zlecić usunięcie kolizji. Do integracji poprawka testu 937f06651. Pełna bramka pozostaje czerwona.
