# Odbiór pętli #13 — NIE

Gałąź codex-petla-odbior3-s25, scalony main c9ce7db787. Stan na 23.12.2026. Bez pushowania. Slot heavy zwolniony.

## Przejazd

0/2 rozliczonych kursów, 0 potwierdzonych wypłat. Win64 Low bdd71de32f z tymczasową sondą (replay.diff, build17.log, 14 regionów, 0 błędów i 9 ostrzeżeń). Sonda usunięta z gry. Osobny profil, fizyka zestawu, sterownik trasy. Odwrócenie kierunku startowego przy spawnie, bez teleportów w trakcie jazdy.

- drive17.log, half17.json, drive18.log. Przyjęcie etap2-powrot, zapis na 3/6 w dw678-03, zamknięcie i ponowne uruchomienie gracza. Ten sam profil i kurs po odczycie, przejechane 6/6 granic. Wcześniej postój po ok. 1158 m na rondzie DW678. Po zmianie reguły zamknięcia szwu dojazd do DW669. Na końcu sterownik GPS utknął przy (114,46, −273,88).
- Powtórzenie z kopii zapisu 3/6, dodatkowe restarty na ostatnim kaflu, punkty dojazdu z drive21.txt i kolejne warianty. Przed zmianą drive16 stanął przy (247,54, −448,30). Po zmianie drive21 przy (247,55, −448,30), szerszy najazd drive27 przy (254,68, −444,77), drive28 przy (252,98, −444,20). Stan Driving. Nie uzyskano gotowości do Confirm ani wypłaty. Drugi kurs UNVERIFIED. Dane 246 PLN w zapisie to warunki oferty.
- Błędy świata obejmowały jednostronną blokadę ronda, scalenie trzech węzłów i zamknięte skrzydło. Override promienia 2 m WORKING_VALUE i otwarcie bramy 12625969946. private2.log potwierdza otwór 6,813 m. Zabezpieczenie po wygenerowaniu prywatnych GLB i world_manifest zablokowało zapis manifestu far-field poza katalogiem. Import Low 64 fragmentów, 211,4 MB, import3.log. Pełny generator i przejazd High UNVERIFIED.
- W sąsiedztwie tylnej osi jest krawężnik o wysokości 0,13 m (curb22.txt). Przyczyna unieruchomienia UNVERIFIED. OverlapSphere wskazuje sąsiadów, nie punkty kontaktu. Przed kolejną zmianą geometrii trzeba zarejestrować kontakty zestawu i sprawdzić wjazd oraz manewr pod rampą. Nie wyłączano kolizji.

## Testy i klasyfikacja

Pełny przebieg sprzed integracji oraz jeden końcowy po scaleniu, Win64. Wcześniejsze wyniki w EditMode.txt i PlayMode.txt. Końcowe w full-final.log i XML 232140. Zmieniła się liczba testów.

| Zestaw | Poprzednio | Po scaleniu |
|---|---|---|
| EditMode | 3082/3212, 4 błędy, 126 pominiętych | 3084/3219, 3 błędy, 132 pominięte |
| PlayMode | 711/770, 13 błędów, 46 pominiętych | 738/799, 12 błędów, 49 pominiętych |
| GIS | 77/77 | 77/77 |

Wszystkie siedem wskazanych przypadków PASS w pełnym przebiegu.

- AssemblyFlagCovers i ImportedHeroLandmarks. Nieaktualny dostęp do MiniJson w teście oraz zależność od zaimportowanych materiałów i landmarków. Po integracji i imporcie oba zielone. Osobny wpływ zasobów UNVERIFIED.
- WorldC_LaneClearance. Test edytorowy wymaga lokalnej sceny, ładowania poza listą buildu i sprzątania po próbie.
- ForestSceneLodsKeepOnePlacementPerTrunk. Brak prototypów wymagał BakeTrees. Test zakładał stałe zagłębienie 0,15 m i liczył warstwy Q10 jako pnie. Zachowane dokładne liczby kandydatów, unikalność pni, kontrola LOD, pokrycie macierzy, tolerancja 1 cm. Spadek mierzony niezależnie na colliderze. Na 101-139 było 206238 kandydatów i 210027 wszystkich macierzy.
- RepeatedTurnaroundsReleaseGeometry. Po przygotowaniu danych i izolacji scen PASS. Nie potwierdzono niezależnego wycieku gry. Poprawiono też test zwalniania atlasu i wywołanie Enqueue.
- Dw678 i Knyszyn. Brak KTL_Q509_DIR dawał Inconclusive. Po imporcie High, BakeTrees i wskazaniu prywatnego katalogu ktl oba PASS. TrafficPassTests wymagał poprawy składni funkcji lokalnych z main.
- Pozostałe EditMode obejmują dwa przypadki LampHalo w prefabach i maskę brzegu Q10Water. PlayMode obejmuje audio, dwa testy KTL, Petla06 x2, Wave27B709, Q10RoadJourney, StartSafety, TrafficContact i Wave23 B609/B610/B615. Po naprawie numeru dokumentu bez nazwy Petla03 i Petla06 4/4 w ui-filter.log. Pełnego zestawu ponownie nie uruchamiano. Pozostałe 3 i 10 wymagają osobnej diagnozy.

## UI i stara gałąź

ui-merged.jpg i PNG dysp/list. Test renderuje panele na przechwyconym tle DrivingLab z nazwą dw669-palety z katalogu. Saldo 420 PLN WORKING_VALUE, pokwitowanie testowe. Nie jest to dowód wypłaty w playerze. W obu skórkach cały przycisk Wróć do bazy mieści się nad dokumentem. Przyjmij zlecenie jest wyłączone przy aktywnym kursie przed i po otwarciu potwierdzenia porzucenia. Na pokwitowaniu nazwa kursu, pełny identyfikator w dymku. Bez nazwy zachowany numer dokumentu. Obejrzano też zestawienia High clear i overcast przed i po z wcześniejszego WIP. Czarne zrzuty ukrytego gracza nie służą jako dowody wizualne.

codex-petla-fix-01-s25 — nie scalać. Porównano cztery pliki. Katalog już zawiera 38500 kg i zaakceptowane dane, stare STATUS i WYNIKI są historyczne. Przeniesiono tylko CargoCatalogTests.cs. Wynik 1/1 w catalog.txt.

## Następny krok lidera

Wstrzymać #13. Odtworzyć dojazd na kopii profil23 z drive27.txt, zmierzyć kontakty na placu i zweryfikować manewr zestawu. Po poprawce powtórzyć dwa pełne kursy z restartem i dwoma potwierdzeniami RampSettlement.Confirm oraz sprawdzić wpisy wypłat. Nie zaliczać samego celu GPS.

## Pliki zmienione względem scalonego main
- Data/Regions/dw669-wiadukt/overrides.yaml
- STATUS.md
- game/Assets/_Project/Gameplay/DeliveryDockAdapter.cs
- game/Assets/_Project/Tests/EditMode/EdgeClosureImportTests.cs
- game/Assets/_Project/Tests/EditMode/FurnitureSignTests.cs
- game/Assets/_Project/Tests/EditMode/KtlFactoryTests.cs
- game/Assets/_Project/Tests/EditMode/Q10FixAtlas.cs
- game/Assets/_Project/Tests/PlayMode/G9SignalClearanceTests.cs
- game/Assets/_Project/Tests/PlayMode/KtlFactoryPlayTests.cs
- game/Assets/_Project/Tests/PlayMode/Petla03Tests.cs
- game/Assets/_Project/Tests/PlayMode/TrafficPassTests.cs
- game/Assets/_Project/Tests/PlayMode/Wave25B622Tests.cs
- game/Assets/_Project/UI/Skins/DeliveryReceiptView.cs
- game/Assets/_Project/UI/Skins/DispatchBoard.cs
- game/Assets/_Project/UI/Skins/DispatchLabels.cs
- game/Assets/_Project/World/Import/WorldEdgeBuilder.cs
- game/Assets/_Project/World/Runtime/Procedural/Q10Forest.cs
- game/Assets/_Project/World/Runtime/Streaming/EdgeClosureRules.cs
- game/Assets/_Project/World/Runtime/Streaming/WorldStreamer.cs
- game/Assets/_Project/World/Runtime/WorldBoundary.cs
- tools/nav-runner/Tests/CargoCatalogTests.cs
