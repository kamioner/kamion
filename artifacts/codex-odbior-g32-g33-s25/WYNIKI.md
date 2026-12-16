# Odbiór G32–33 i traffic-20 na Win64, 16.12.2026

**21/21 kart PASS.** Unity 6000.3.28f1, gałąź codex-odbior-g32-g33-s25, baza main c250c424d. Końcowe game/ identyczne z 91f1dd2a0. Pełne przebiegi bez filtrów. PlayMode ma kod 2 przez jeden nierozstrzygnięty test spoza kart.

| Baza / tryb | Razem | PASS | FAIL | Nierozstrzygnięte | Pominięte | XML z 16.12 |
|---|---:|---:|---:|---:|---:|---|
| 8d1d2d65b EditMode |2699|2509|1|0|189|195643|
| c2c25c0f3 EditMode po regeneracji |2712|2551|0|0|161|201846|
| PlayMode |727|683|1|1|42|202826|
| 0e6255178 EditMode |2786|2625|0|0|161|204003|
| PlayMode |728|684|1|1|42|204542|
| 38df2076e EditMode |2799|2638|0|0|161|205724|
| PlayMode |734|690|1|1|42|210328|
| 91f1dd2a0 PlayMode |734|691|0|1|42|211440|
| 0426d80f5 EditMode |2799|2638|0|0|161|212516|

Liczba testów zmieniała się wraz ze scaleniami i dostępnością prefabów. Końcowe XML to playmode-20261216-211440.xml i editmode-20261216-212516.xml. Klasy kart G32 i G33 sprawdzono w EditMode, TrafficPoolTests w PlayMode.

| Karta | Commit scalenia | Wynik | PASS/razem | Przykład |
|---|---|---|---:|---|
| g32-b903 | 8f3123fff | PASS | 5/5 | B903Tests.MissingLowIsUnavailableBeforeAcquire |
| g32-b906 | 24c3f9570 | PASS | 3/3 | B906Tests.RecoveryChecksIdentityAndUsesActualTopUp |
| g32-b911 | 9f76a544a | PASS | 5/5 | B911Tests.ConflictHoldsGearUntilOneGateRemains |
| g32-b913 | a6e001099 | PASS | 3/3 | B913Tests.BatchThenRestart |
| g32-b914 | 801c791ec | PASS | 1/1 | B914Tests.EngagedGearDuringShiftAndNeutralCancellation |
| g32-b933 | e558baced | PASS | 1/1 | B933Tests.LoadedReleaseSettlesLikeSoloAndRepeatedReleaseIsInert |
| g32-b938 | dcfb8b65d | PASS | 1/1 | B938Tests.SwitchCompanyWithOpenQuote |
| g32-b939 | dfdca94d2 | PASS | 2/2 | B939Tests.ResetOnlyCurrentForcesSurvivesReload |
| g32-b940 | 4e19241de | PASS | 2/2 | B940Tests.NewGoalCancelsAcceptedWorkBeforePublication |
| g32-b941 | 72c3899bb | PASS | 1/1 | B941Tests.StopsPaymentAndPreviousVerifiedCopy |
| g33-b1001 | a1cd2f8ff | PASS | 3/3 | B1001Tests.EachSideKeepsFirstOccurrenceOrder |
| g33-b1002 | 15dc186d1 | PASS | 1/1 | B1002Tests.UnlockingDeliveryFollowsPaymentOrderAndSurvivesLaterPayments |
| g33-b1003 | a551357cb | PASS | 1/1 | B1003Tests.RestoringOneDefinitionOnlyChangesTheNewReport |
| g33-b1004 | 46859f922 | PASS | 2/2 | B1004Tests.AddsOnlyNewShortagesAndStopsAtUnrelatedOpening |
| g33-b1005 | 438bd9498 | PASS | 5/5 | B1005Tests.DayChangeFollowsJournalOrder |
| g33-b1006 | cf95c757d | PASS | 5/5 | B1006Tests.MissingQuotePreventsComparisonOnEitherSide |
| g33-b1007 | f9042a069 | PASS | 5/5 | B1007Tests.MissingPriceLeavesShortfallUnknown |
| g33-b1008 | 922c1212c | PASS | 6/6 | B1008Tests.AvailabilityFollowsEachCost |
| g33-b1009 | a4032139a | PASS | 4/4 | B1009Tests.IncompleteOrReversedWindowHasNoResult |
| g33-b1010 | 598f256b1 | PASS | 3/3 | B1010Tests.MissingRouteOrInvalidPositionHasNoTime |
| traffic-20 | 0e6255178 | PASS | 1/1 | TrafficPoolTests.MirrorCapacityAndReuse |

## Diagnoza i zmiany

- TruckAssetBuilder.BuildBatch odtworzył lokalne prefaby poza gitem (truck.log). TrailerAxleSyncTests przeszedł po odtworzeniu ContactShadowCaster.
- HornRattlePlayModeTests dwukrotnie zliczył na asfalcie jedno zdarzenie zamiast zera. Włączony main zawierał już e1d533b63 z osobnym licznikiem B912. Test przeszedł.
- Po dołączeniu c250c424d kompilację zatrzymały trzy CS0118 (test-editmode-20261216-205642.log, bez XML). W game/Assets/_Project/Tests/PlayMode/TrafficSnapshotTests.cs commit 38df2076e zmienia alias Vehicle na PassVehicle.
- W tym samym katalogu TrafficPortalTests.cs porównywał 2,00000095 z 2,0 po przesunięciu o 500 m. Commit 91f1dd2a0 dopuszcza jeden krok float przy 500 m (2^-15 m) wyłącznie dla współrzędnej po transformacji. Obie klasy łącznie 5/5 PASS. Bez zmian kodu wykonawczego. Pozostałe zmiany to STATUS.md i ten raport.
- Budżety GIS 77 PASS w 105,47 s przez wgpy.cmd (gis.log, gis.xml). Zestawy test_budget_0221, test_typology_0238, test_world_v31 i test_hero_bridge.
- DrivingLab PC High 960×540, 59 PNG na przebieg. Obejrzano porownanie.png, wiersze przed-clear, przed-overcast, po-clear, po-overcast. Przed regeneracją sama naczepa i widok drogi bez wnętrza. Po regeneracji w obu pogodach widać cały zestaw, kabinę i cienie pod kołami. Pomiędzy seriami zmieniła się też baza kodu.
- Przywrócono QualitySettings i zwolniono heavy. Pozostawiono 11 nieśledzonych .meta Unity. Bez budowy playera, zmian ścieżki #12, importu WorldC, generowania świata i pushowania.

## Dla lidera

Włączyć poprawki testów po sprawdzeniu ewentualnych równoległych zmian traffic. Powtórzyć pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 po zajęciu slotu w projekcie z zaimportowaną sceną WorldC. G9SignalClearanceTests.WorldC_LaneClearance pozostaje UNVERIFIED B-008, ponieważ scena nie jest dostępna do załadowania. Zachowano warunek testu.
