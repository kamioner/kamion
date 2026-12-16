# Odbiór G34 i G35 · Win64 · 16–17.12.2026

**34/34 kart PASS, 137/137 przypadków EditMode.** G34 18 kart i 84 testy, G35 16 kart i 53 testy. Pełny PlayMode pozostaje otwarty przez WorldC. Unity 6000.3.28f1 skompilowało game/ na codex-odbior-g34-g35-s25, baza a0ccf72ae. Oba tryby bez filtrów, D107.

|Tryb i stan lokalnych zasobów|Razem|PASS|FAIL|Nierozstrzygnięte|Pominięte|Unity exit|XML|
|---|---:|---:|---:|---:|---:|---:|---|
|EditMode przed|2852|2662|1|0|189|2|editmode-20261216-230537.xml|
|PlayMode przed|737|656|35|3|43|2|playmode-20261216-232036.xml|
|EditMode po|2852|2691|0|0|161|0|editmode-20261216-234238.xml|
|PlayMode po|737|694|0|1|42|2|playmode-20261216-234910.xml|

Indeksy [triage34](../codex-game-triage34-s25/WYNIKI.md) i [triage35](../codex-game-triage35-s25/WYNIKI.md) pokrywają się ze scaleniami i klasami testowymi w XML po regeneracji. B1115Tests jest w globalnej przestrzeni nazw. Nie brakuje kart z indeksów. B1028 i B1029 odłożono poza indeks, pozostają UNVERIFIED do odbioru po implementacji. Poprzedni odbiór codex-odbior-g34-s25 (a075360fc) liczył też traffic-20, poza tym zakresem. B845 EvictedPagesAreCollectibleOnEveryReturn przeszedł w końcowym PlayMode. Nie powielano poprawek.

|Karta|Tryb|Wynik|PASS/razem|Przykładowy test|
|---|---|---|---:|---|
|g34-B1011|EditMode|PASS|5/5|OnlyOneWithdrawalCoincidesWithClosure|
|g34-B1012|EditMode|PASS|2/2|EmptyDepartureStaysEmptyAfterUnlock|
|g34-B1013|EditMode|PASS|3/3|KeepsLedgerOrderAndReasonsAcrossMapChanges("  ")|
|g34-B1014|EditMode|PASS|6/6|DifferenceIsMeasuredMinusPlanned(10,15,15,22.5d,7.5d)|
|g34-B1015|EditMode|PASS|8/8|FirstPaidEntryAfterEachGapAppearsOnlyOnceDayCloses(0,0)|
|g34-B1016|EditMode|PASS|6/6|LongestFullEdgeRun(9,4,True,0,1,11)|
|g34-B1017|EditMode|PASS|7/7|MissingKeyReturnsNoWaypoint("x","c","A")|
|g34-B1018|EditMode|PASS|14/14|InvalidInputHasNoEta(50,150,100,-1)|
|g34-B1019|EditMode|PASS|10/10|BothDirectedEdgesMustMatch(2,6)|
|g34-B1020|EditMode|PASS|5/5|RebuiltListSkipsForeignGateWithSameId|
|g34-B1021|EditMode|PASS|2/2|DispatcherToWaybill|
|g34-B1022|EditMode|PASS|1/1|FilterSurvivesBothSkinChangesAndEmptyResultsWithinOneProfile|
|g34-B1023|EditMode|PASS|2/2|B1023_Dyspozytornia|
|g34-B1024|EditMode|PASS|3/3|OnlyExactMatchesCountTowardsOccurrence|
|g34-B1025|EditMode|PASS|2/2|SharedComparisonState("Dyspozytornia")|
|g34-B1026|EditMode|PASS|2/2|AfterWinnerWithdraws_LowestFittingIdGetsTheBay(False)|
|g34-B1027|EditMode|PASS|1/1|SecondGroupMustWaitForOwnerToExit|
|g34-B1030|EditMode|PASS|5/5|ComparesIndependentRanges(9,1,6,3,-5)|
|g35-B1101|EditMode|PASS|8/8|KeepsFirstOccurrenceInDepartureOrder("ABC","CDA","AC")|
|g35-B1102|EditMode|PASS|2/2|EmptyInputProducesNoGroupsOrIncompleteIds|
|g35-B1103|EditMode|PASS|2/2|ExcludesTripsOutsideEitherExplicitSet|
|g35-B1104|EditMode|PASS|4/4|EmptyAndIncompleteMapsHaveUnknownBalance|
|g35-B1105|EditMode|PASS|3/3|EmptyHistoryHasNoReturns|
|g35-B1106|EditMode|PASS|3/3|CountsOnlyTheSelectedGate(False)|
|g35-B1107|EditMode|PASS|3/3|InvalidCapacityThrowsEvenWithoutSelection(0)|
|g35-B1108|EditMode|PASS|1/1|CountsUniqueIdsAcrossFilterChangesAndRejectsForeignRowsOrProfiles|
|g35-B1109|EditMode|PASS|2/2|MissingVariantAndMissingEstimatesHaveDistinctStates|
|g35-B1110|EditMode|PASS|3/3|EqualCostsTieDespiteDifferentVolumes|
|g35-B1111|EditMode|PASS|1/1|OnlyCommonClientCrossingThresholdReportsThirdPayment|
|g35-B1112|EditMode|PASS|3/3|MinimumIncludesIdleDayInAscendingOrder(False)|
|g35-B1113|EditMode|PASS|10/10|ComparesResultsDespiteDifferentOpenings(1,2,3,3,3,0)|
|g35-B1114|EditMode|PASS|1/1|GroupsByFuelShortfallInInputOrderKeepingVariantsOfOneOffer|
|g35-B1115|EditMode|PASS|4/4|EmptyMapHasNoRateOrIds|
|g35-B1116|EditMode|PASS|3/3|NoVisitsMeansNoRuns|

## Diagnostyka i dowody

Przed regeneracją zawiódł TrailerAxleSyncTests.ArtPrefab_ContactShadows_FollowAllSuspensionPivots. PlayMode zgłaszał m.in. błędy otwierania DrivingLab i projekcji kamery. Game.Editor.Setup.TruckAssetBuilder.BuildBatch odtworzył lokalny zestaw (truck.log). Po regeneracji oba tryby bez FAIL. Cztery zestawy GIS przez wgpy.cmd dały 77 PASS (budget.txt).

Obejrzano zestawienia przed.jpg i po.jpg z PNG DrivingLab High 960×540, clear i overcast. Przed widać samą naczepę i plac zamiast wnętrza. Po widać cały zestaw, deskę i lusterka. Katalogi przed-* i po-* zawierają oryginały, kontrola-* to dodatkowe rendery sprzed regeneracji. Dowody wraz z XML i logami są lokalnie oraz w C:/Users/matma/Documents/Claude/kamion/artifacts/codex-odbior-g34-g35-s25.

W Git zmieniono STATUS.md i niniejszy raport. Unity utworzyło 11 nieśledzonych .meta poza kartami, pozostawionych bez usuwania i bez commitu. Bez zmian kodu, ustawień, pakietów, asmdef, świata ani buildu #12.

## Lider

G9SignalClearanceTests.WorldC_LaneClearance pozostaje UNVERIFIED B-008 z braku importu WorldC. Po imporcie na projekcie odbiorowym, sprawdzeniu PHONE_RUN i zajęciu heavy uruchomić pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 i zwolnić slot w finally. Oba sloty tego odbioru zwolniono w finally.
