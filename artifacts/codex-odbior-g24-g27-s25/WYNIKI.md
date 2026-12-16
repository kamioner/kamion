# Odbiór G24–27 na Win64, 16.12.2026

**66/66 kart w zakresie z 16.12 ma PASS w wykonanych kontrolach. Pełny PlayMode pozostaje otwarty.** Dodatkowe trzy PASS w tabeli dotyczą g16-raport, traffic-11 i traffic-12. Unity 6000.3.28f1 skompilowało projekt. Gałąź codex-odbior-g24-g27-s25, baza main 969ecc1d0, EditMode a9bad3e0c i PlayMode b2d4f1ab4 z identycznym game/. Pełne przebiegi bez filtrów.

| Baza i tryb | Razem | PASS | FAIL | Nierozstrzygnięte | Pominięte | XML z 16.12 |
|---|---:|---:|---:|---:|---:|---|
| 0e706ef32 EditMode przed regeneracją |2579|2389|1|0|189|060021|
| EditMode po regeneracji |2579|2417|1|0|161|061817|
| PlayMode |686|644|0|1|41|062518|
| EditMode powtórzony |2579|2418|0|0|161|063559|
| f8078e03d EditMode |2582|2421|0|0|161|071656|
| PlayMode przed poprawką |694|651|1|1|41|072345|
| EditMode po poprawce |2582|2421|0|0|161|073628|
| PlayMode po poprawce |694|652|0|1|41|074137|
| 969ecc1d0 EditMode |2606|2445|0|0|161|075223|
| 969ecc1d0 PlayMode |701|659|0|1|41|075946|

Końcowe pliki editmode-20261216-075223.xml (exit 0) i playmode-20261216-075946.xml (exit 2). G9SignalClearanceTests.WorldC_LaneClearance wymaga importu WorldC (B-008). Lider powinien powtórzyć test w projekcie z zaimportowaną sceną. Nie zmieniano warunku testu.

## Naprawa i dowody

- Stary lokalny prefab naczepy nie miał ContactShadowCaster. TruckAssetBuilder.BuildBatch odtworzył zestaw poza gitem (truck.log). RegionSelectTests.BootGroupReturn raz zwrócił a2 zamiast a3. Kolejne pełne przebiegi przeszły bez zmiany kodu tego testu. Obserwować powtarzalność.
- B627 przy 440 px i czcionce 42 px wychodził o 98 px poza kwit. W obu plikach UI/Skins/Resources/Skins/{dysp,list}/M12/panel.uss dodano flex-wrap do par na kwicie. Kwota przechodzi pod podpis w całości. Po zmianie 0 px w obu skórkach, bez obcięcia ani rozdzielenia PLN. Model i asercje bez zmian. Próby diagnostyczne B627 073441 i 073539 poza tabelą przebiegów. Zmiany w pliki.txt i zmiany.diff.
- Obejrzano kwit.png i zestawienia DrivingLab PC High 960×540 clear i overcast (przed.png, po.png, final.png). Przed regeneracją brak kabiny i ciągnika, po niej pełny zestaw w obu pogodach. Po poprawce USS bez widocznej zmiany położenia zestawu. Obraz kwitu dokumentują osobne zrzuty i wyniki.tsv w kwit-przed oraz kwit-po. Kadry DrivingLab wykonano przed dołączeniem B719.
- GIS 94 PASS na d5ae0a9a7 (gis.xml, gis.log), w tym cztery wymagane zestawy budżetowe, B616, B620 i dwa zestawy Podlasia. B715, B729 i B730 exit 0. Dla gpu-bake-wies sprawdzono nagłówki i zgodność liczby trójkątów 24 GLB z metadanymi (check.py, glb.log). Bez oceny wyglądu wsi w WorldC.
- Bez budowy playera, zmian ścieżki #12, importu WorldC i pushowania. Slot heavy zwolniony. QualitySettings przywrócono. Poza commitem zostało 11 nowych .meta Unity (10 KTL i trasa Antoniuk). Poza game/ w commicie są STATUS.md i niniejszy raport.

## Karty

PASS oznacza pozytywny wynik wykonanych kontroli. Pominięto opcjonalne zrzuty M07 i M11 bez zmiennych KAMION_M07_CAPTURE i KAMION_M11_CAPTURE. Kreska oznacza kontrolę poza NUnit i pytest. Plik cards.txt wiąże karty z testami. Dowody są w artifacts/codex-odbior-g24-g27-s25/.

| Karta | Scalona w | Wynik | PASS / razem | Przykład |
|---|---|---|---:|---|
| g16-firma | f09a676be | PASS | 2/2 | Wave16CompanyProfileTests.InvalidSelectionPreservesActiveAndNameIsNeverAPath |
| g16-klient | 127a81b17 | PASS | 2/2 | Wave16CustomerOffersTests.ExternalThresholdReevaluatesExistingReceipts |
| g16-koszt | 7f87e4169 | PASS | 8/8 | Wave16FuelLedgerTests.InvalidPriceCannotReplaceDefaults |
| g16-raport | 164644975 | PASS | 2/2 | Wave16DailyStatementTests.MidnightSeparatesSettlementsAndFuelWithoutPostingTwice |
| g16-stacja | ba6409f6b | PASS | 5/5 | Wave16FuelStationTests.ExactBoundaryRetryAndFullTank |
| g16-wznowienie | 7f1dae484 | PASS | 10/10 | Wave16DeliveryRecoveryTests.AnotherReceiptForSameDefinitionCannotCloseTrip |
| g24-akcja | bdc372fca | PASS | 2/2 | Wave24B629Tests.KeyboardPurchase |
| g24-bariera | b38092e53 | PASS | 2/2 | Wave24B612Tests.ParallelRoadDoesNotSupplyLeader |
| g24-kolejnosc | 70ef2e4bc | PASS | 1/1 | Wave24B623Tests.DeliveryOrderPreservesContactAndHeightChangeIsLocated |
| g24-normalne | 924651e35 | PASS | 2/2 | Wave24B618Tests.CheckCurve |
| g24-polnoc | 7669a6667 | PASS | 4/4 | Wave24B603Tests.EarliestDayWinsEvenWhenJournalIsUnordered |
| g24-przesuniecie | 7d30ec5f0 | PASS | 1/1 | Wave24B611Tests.QueueKeepsSpacingAcrossOriginShift |
| g24-przeswit | 7e0c60eaa | PASS | 2/2 | Wave24B619Tests.Clearance |
| g24-tankowanie | 43733a56f | PASS | 7/7 | Wave24B607Tests.GapAndRetryKeepOriginalAttributionAcrossReads |
| g24-wiadukt | 0a3e76b5c | PASS | 2/2 | Wave24B613Tests.QueueOnlyAffectsItsOwnLevel |
| g24-zatoka | b107ddb8b | PASS | 2/2 | Wave24B614Tests.MiddleWithdraws_LowestWaitingIdTakesBay |
| g25-anulowanie | 45a17f6c2 | PASS | 1/1 | Wave25B622Tests.RepeatedTurnaroundsReleaseGeometry |
| g25-bajty | 5c0730b9f | PASS | 5/5 | test_wave25_b616.test_balance_shared_overlap |
| g25-blad | d6407686f | PASS | 1/1 | Wave25B628Tests.LatestCareerErrorSurvivesSkinChangesUntilSuccess |
| g25-firma | ac81b6033 | PASS | 6/6 | Wave25B608Tests.EmptyKeysAndBlankNamesAreRejected |
| g25-klawiatura | 89fed0ebb | PASS | 2/2 | Wave25B626Tests.EnterClose |
| g25-ogrodzenie | 432cbc599 | PASS | 5/5 | test_wave25_b620.test_cut_concave_corner_and_reverse |
| g25-ostrzezenia | a855c6811 | PASS | 1/1 | Wave25B630Tests.ParkingBrakeOnFrozenCab |
| g25-waluta | d62aff20d | PASS | 1/1 | Wave25B627Tests.CurrencyStaysWithLastDigitAfterSkinChange |
| g25-wpis | e530f50fe | PASS | 3/3 | Wave25B624Tests.ClearedExistingGoal |
| g25-znak | 7344530a0 | PASS | 2/2 | Wave25B621Tests.MissingEyeIsDistinctFromOccludedSign |
| g26-archiwum | 5ed51f51b | PASS | — | test-g26-b729-match.ps1 • uszkodzonyPNG |
| g26-brama | abf5ae098 | PASS | 6/6 | Wave26B702Tests.ArrivalClearsWarningAndKeepsManeuverChecks |
| g26-dok | 06dce1495 | PASS | 5/5 | Wave26B703Tests.CorrectAngleLeaveAndReturnWithoutAcceptingAgain |
| g26-oferty | 6cfa758e8 | PASS | 2/2 | Wave26B706Tests.RequiresPaidEntryInActiveLedgerAndRegisteredRecipient |
| g26-pedal | 00272d282 | PASS | 3/3 | Wave26B723Tests.Covers_RejectsStationaryAndShortTravel |
| g26-plac | ce9d93f3e | PASS | 7/7 | Wave26B701Tests.OtherProfileCannotResumeCopiedCheckpoint |
| g26-polnoc | 96fb7282b | PASS | 3/3 | Wave26B704Tests.MidnightPaymentChangesBalanceImmediatelyButAppearsInNextReport |
| g26-powrot | cd4900734 | PASS | — | B715 Probe • migracja A→B i B→A |
| g26-szablon | 685a3adb2 | PASS | 5/5 | Wave26B722Tests.DiagnoseBinding |
| g26-wynik | cfa43fc31 | PASS | 6/6 | Wave26B705Tests.HistoricalCostsSurviveRepricingAndOtherDelivery |
| g26-zator | d4ab37fe7 | PASS | 1/1 | Wave26B708Tests.BlockedExitDelaysSingleGrantRegardlessOfRequestOrder |
| g26-zrodla | 16f471c86 | PASS | — | test-g26-b730-sources.ps1 • only-geo |
| g27-filtr | 0d964eee6 | PASS | 4/4 | Wave27B718Tests.EmptyResultCanBeCleared |
| g27-fokus | 52b64011d | PASS | 2/2 | Wave27B720Tests.Dyspozytornia |
| g27-kat | 76882fa2b | PASS | 2/2 | Wave27B727Tests.SettledColumnTracksProfileAcrossRangeChanges |
| g27-luk | 4efa29dd9 | PASS | 2/2 | Wave27B710Tests.CompareTrailerClearance |
| g27-nazwy | 9486fb9b2 | PASS | 1/1 | Wave27B721Tests.SenderThenReceiver |
| g27-os | fe44b71c9 | PASS | 10/10 | Wave27B724Tests.BothPolaritiesWithOffsetCentre |
| g27-podglad | 98186fa8d | PASS | 3/3 | Wave27B719Tests.RecreateOffersWithSameSelection |
| g27-skret | c17bfccae | PASS | 4/4 | Wave27B707Tests.QueueWaitsForWholeRig |
| g27-usb | 1399c83e1 | PASS | 3/3 | Wave27B725Tests.NameFallbackRespectsKnownVendor |
| g27-wjazd | fba100cfe | PASS | 2/2 | Wave27B709Tests.Entrance |
| g27-wznowienie | 2ee7f9eca | PASS | 3/3 | Wave27B726Tests.EachLossRequiresFreshConfirmationAfterReturn |
| g27-zjazdy | 145df8f98 | PASS | 1/1 | Wave27B713Tests.KnyszynskaToKleeberga_ExitFollowsDirectedGraph |
| g27-zwezenie | 30a615909 | PASS | 6/6 | Wave27B711Tests.ChangedBlockerStartsNewThreeVehicleCycle |
| gpu-bake-wies | 5cd148654 | PASS | — | check.py • 24 GLB, nagłówki i trójkąty LOD0/1 |
| traffic-07 | afe9a9be5 | PASS | 2/2 | TrafficColumnTests.Arc |
| traffic-08 | d20f3e385 | PASS | 1/1 | TrafficBayTests.MinimumAndDeparture |
| traffic-09 | efd762a11 | PASS | 1/1 | TrafficBusTests.RegionalLoop |
| traffic-10 | 0e78fcc14 | PASS | 4/4 | TrafficConnectorTests.ClearanceIncludesTrailerBehindPivot |
| traffic-11 | 2e1ebcf0c | PASS | 3/3 | TrafficConflictTests.BlockedExitThenCrossingWaitsForRear |
| traffic-12 | a59b42c33 | PASS | 6/6 | TrafficPriorityTests.ClosedApproachesCannotClaim |
| ui-07 | 3c5f1f664 | PASS | 2/3 | SkinM07.ActionsAndFocus |
| ui-08 | 536e3180a | PASS | 4/4 | SkinM08.Capture |
| ui-09 | 64f080ef1 | PASS | 5/5 | SkinM09.CaptureLayers |
| ui-10 | 4473ee50c | PASS | 5/5 | SkinM10.ActionsFocusAndSwitch |
| ui-11 | 3229a9756 | PASS | 8/9 | SkinM11.ManeuverAndDelivery |
| ui-12 | 4f0273d75 | PASS | 10/10 | SkinM12.BackOnlyOnError |
| ui-13 | 06eb78e1a | PASS | 9/9 | SkinM13.CaptureLayers |
| ui-14 | 9fa857e20 | PASS | 11/11 | SkinM14.CaptureLayers |
| ui-15 | 3a96c4ceb | PASS | 9/9 | SkinM15.ActionsAndReturn |
| ui-16 | b8a2d0b3e | PASS | 10/10 | SkinM16.ActionsAndFocus |
| ui-17 | d54ad2847 | PASS | 7/7 | SkinM17.ActionsAndFocus |
