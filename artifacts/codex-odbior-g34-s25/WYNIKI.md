# Odbiór G34 i traffic-20, Win64, 16.12.2026

**19/19 scalonych kart PASS, 85/85 testów kart.** Pełny PlayMode pozostaje otwarty. Unity 6000.3.28f1, gałąź codex-odbior-g34-s25, baza 095191d47 zgodna z main w chwili startu. Po wznowieniu scalono main 630693abc w 7adfc7f33. XML potwierdza 84 PASS G34 i 1 PASS traffic-20. B1028 i B1029 bez scalenia i testów pod tymi identyfikatorami w bazie, poza wynikiem. Wykonano pełne przebiegi bez filtrów.

| Tryb i końcówka nazwy XML | Razem | PASS | FAIL | Nierozstrzygnięte | Pominięte | Kod Unity |
|---|---:|---:|---:|---:|---:|---:|
| EditMode przed regeneracją 212528 |2799|2609|1|0|189|2|
| EditMode 945aafc6c 213849 |2799|2638|0|0|161|0|
| PlayMode 214405 |737|693|1|1|42|2|
| PlayMode 15cf83f4b 215425 |737|694|0|1|42|2|
| EditMode po scaleniu 223901 |2799|2638|0|0|161|0|
| PlayMode po scaleniu 224713 |737|693|1|1|42|2|
| PlayMode b52b3ff98 230040 |737|694|0|1|42|2|

| Karta | Tryb | Wynik | PASS/razem | Przykładowy test |
|---|---|---|---:|---|
| B1011 | EditMode | PASS | 5/5 | OnlyOneWithdrawalCoincidesWithClosure |
| B1012 | EditMode | PASS | 2/2 | EmptyDepartureStaysEmptyAfterUnlock |
| B1013 | EditMode | PASS | 3/3 | KeepsLedgerOrderAndReasonsAcrossMapChanges |
| B1014 | EditMode | PASS | 6/6 | DifferenceIsMeasuredMinusPlanned |
| B1015 | EditMode | PASS | 8/8 | FirstPaidEntryAfterEachGapAppearsOnlyOnceDayCloses |
| B1016 | EditMode | PASS | 6/6 | LongestFullEdgeRun |
| B1017 | EditMode | PASS | 7/7 | MissingKeyReturnsNoWaypoint |
| B1018 | EditMode | PASS | 14/14 | InvalidInputHasNoEta |
| B1019 | EditMode | PASS | 10/10 | BothDirectedEdgesMustMatch |
| B1020 | EditMode | PASS | 5/5 | RebuiltListSkipsForeignGateWithSameId |
| B1021 | EditMode | PASS | 2/2 | SelectionFollowsReceiptAcrossSkins |
| B1022 | EditMode | PASS | 1/1 | FilterSurvivesBothSkinChangesAndEmptyResultsWithinOneProfile |
| B1023 | EditMode | PASS | 2/2 | ReturnToUniqueVariant |
| B1024 | EditMode | PASS | 3/3 | OnlyExactMatchesCountTowardsOccurrence |
| B1025 | EditMode | PASS | 2/2 | SharedComparisonState |
| B1026 | EditMode | PASS | 2/2 | AfterWinnerWithdraws_LowestFittingIdGetsTheBay |
| B1027 | EditMode | PASS | 1/1 | SecondGroupMustWaitForOwnerToExit |
| B1030 | EditMode | PASS | 5/5 | ComparesIndependentRanges |
| traffic-20 | PlayMode | PASS | 1/1 | MirrorCapacityAndReuse |

## Naprawy i dowody

- Pierwsza kompilacja 212336 zatrzymała się na trzech CS0118. W game/Assets/_Project/Tests/PlayMode/TrafficSnapshotTests.cs alias PassVehicle usuwa kolizję z przestrzenią nazw Vehicle (bfb5ba4a0).
- TrailerAxleSyncTests.ArtPrefab_ContactShadows_FollowAllSuspensionPivots wykrył brak ContactShadowCaster. Game.Editor.Setup.TruckAssetBuilder.BuildBatch odtworzył lokalny zestaw poza gitem (truck.log). Obejrzano zestawienia PNG DrivingLab PC High 960×540 przed i po, clear i overcast. Przed widać samą naczepę i plac w ujęciach kabiny, po również ciągnik i wnętrze. Oryginały w przed-* i po-*, podglądy przed.jpg i po.jpg.
- W game/Assets/_Project/Tests/PlayMode/TrafficPortalTests.cs (15cf83f4b) porównanie po przesunięciu o 500 m dało 2,00000095 i 2,0. Tolerancja jednego kroku float przy −498 m wynosi 1/32768 m. Pozostałe asercje i kod gry bez zmian. Konflikt przy scaleniu dotyczył tylko zapisu tej samej tolerancji. Zachowano stałą shiftedUlp z main. Oba testy TrafficPortalTests przeszły w obu powtórkach.
- Cztery zestawy GIS przez wgpy.cmd, 77 PASS (budget.txt). Pliki XML i logi Unity obok raportu. QualitySettings.asset przywrócono. 11 wygenerowanych plików .meta pozostaje nieśledzonych. Bez zmian pakietów, asmdef, builda #12, bez push i zmian na main. Powtórka GIS po scaleniu 77 PASS (budget-merge.txt).

- W game/Assets/_Project/Tests/PlayMode/Wave30B845Tests.cs przy lap=2 wykryto retained=1. Test oddaje klatkę przed GC, żeby zakończyć wywołania na stosie. Asercje bez zmian. Pełna powtórka przeszła dla B845. Jeden przebieg nie wyklucza sporadycznych nawrotów. Po ostatnim EditMode zmieniono wyłącznie test PlayMode i dokumentację.

## Dla lidera

Po integracji powtórzyć na projekcie z zaimportowanym WorldC po sprawdzeniu PHONE_RUN i zajęciu heavy poleceniem pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64. G9SignalClearanceTests.WorldC_LaneClearance pozostaje UNVERIFIED B-008 z braku importu. W tym odbiorze nie generowano świata.
