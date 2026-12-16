# Odbiór Win64 • G23, G16, traffic, UI i nav

31/31 kart ma zaliczone testy funkcjonalne. Pełny PlayMode pozostaje nierozstrzygnięty. Unity 6000.3.28f1, main 759b6bbf5 scalony do codex-odbior-g22-g23-s25 (e0a2ca782). Kompilacja OK. Bez filtrów.

| Przebieg | Razem | PASS | FAIL | Nierozstrzygnięte | Pominięte | Kod Unity |
|---|---:|---:|---:|---:|---:|---:|
| EditMode przed |2500|2309|2|0|189|brak potwierdzenia|
| EditMode po |2557|2396|0|0|161|0|
| PlayMode po |650|608|0|1|41|2|

Nie ma wcześniejszego XML PlayMode. Po aktualizacji kodu i wygenerowaniu prefabów TruckAssetBuilder.BuildBatch ustąpiły błędy TrailerAxleSyncTests (null) i TruckLampLensTests (timeout). Nie da się wyodrębnić wpływu każdej zmiany. Bez korekt C# i limitów. Budżety GIS 77/77.

## Karty

Licznik obejmuje całą klasę, w tym pominięcia. PASS* oznacza pominięcie jednego opcjonalnego zrzutu z powodu braku odpowiedniej zmiennej KAMION_Mxx_CAPTURE (02, 05, 07, 11). SHA wskazuje scalenie.

| Karta | SHA | Wynik | PASS/razem | Przykład |
|---|---|---|---:|---|
| g16-koszt | 7f87e4169 | PASS | 8/8 | Wave16FuelLedgerTests.InvalidPriceCannotReplaceDefaults |
| g16-wznowienie | 7f1dae484 | PASS | 10/10 | Wave16DeliveryRecoveryTests.AnotherReceiptForSameDefinitionCannotCloseTrip |
| g23-cena | 349d859de | PASS | 6/6 | Wave23B602Tests.FullTankIsNotAPortion |
| g23-dojazd | 8ed2c2d6e | PASS | 5/5 | Wave23B606Tests.EqualCostsTie |
| g23-glify | 03ac5320f | PASS | 2/2 | Wave23B625Tests.LostStrokeIsReportedWithTownAndCodePoint |
| g23-hamowanie | 5e9489c86 | PASS | 1/1 | Wave23B609Tests.MixedLengths |
| g23-klient | 4fbff92b3 | PASS | 1/1 | Wave23B605Tests.FirstPaymentsSurviveRetryFourthPaymentAndReload |
| g23-kwity | 12d6c5608 | PASS | 4/4 | Wave23B604Tests.CopiesAndSeparateJournalsAreIndependent |
| g23-osie | ce533f5a4 | PASS | 4/4 | Wave23B617Tests.CompareAxleSupport |
| g23-ruszanie | 53ea7dcf7 | PASS | 2/2 | Wave23B615Tests.CompareSimulatedFrames |
| g23-saldo | e582411ec | PASS | 5/5 | Wave23B601Tests.BalancedDaysWithDuplicateHaveNoAlarm |
| g23-szarpanie | c9250e81b | PASS | 2/2 | Wave23B610Tests.CompareStops |
| nav-industrialc | 7cbfd0aaa | PASS | 23/23 | NavRoutingTests.Region_ManyPairs_RespectOnewayAndRestrictions |
| traffic-07 | afe9a9be5 | PASS | 2/2 | TrafficColumnTests.Arc |
| traffic-08 | d20f3e385 | PASS | 1/1 | TrafficBayTests.MinimumAndDeparture |
| traffic-09 | efd762a11 | PASS | 1/1 | TrafficBusTests.RegionalLoop |
| ui-01 | 6c58b8e65 | PASS | 5/5 | SkinM01.DriveAfterMenuClosed |
| ui-02 | 9a3c049e4 | PASS* | 5/6 | SkinM02.ConfirmSurvivesSwitchAndReturnsFocus |
| ui-03 | a96cbc7de | PASS | 8/8 | SkinM03.CancelWithoutSaving |
| ui-04 | b17413960 | PASS | 6/6 | SkinM04.CreditsAndEmptyDocument |
| ui-05 | d6c330a07 | PASS* | 4/5 | SkinM05.CommandsAndReturn |
| ui-06 | 8e661e46c | PASS | 7/7 | SkinM06.AxlesSurviveSwitch |
| ui-07 | 3c5f1f664 | PASS* | 2/3 | SkinM07.ActionsAndFocus |
| ui-08 | 536e3180a | PASS | 4/4 | SkinM08.Capture |
| ui-09 | 64f080ef1 | PASS | 5/5 | SkinM09.CaptureLayers |
| ui-10 | 4473ee50c | PASS | 5/5 | SkinM10.ActionsFocusAndSwitch |
| ui-11 | 3229a9756 | PASS* | 8/9 | SkinM11.ManeuverAndDelivery |
| ui-12 | 4f0273d75 | PASS | 10/10 | SkinM12.BackOnlyOnError |
| ui-13 | 06eb78e1a | PASS | 9/9 | SkinM13.CaptureLayers |
| ui-14 | 9fa857e20 | PASS | 11/11 | SkinM14.CaptureLayers |
| ui-wiernosc | acfe1879f | PASS | 1/1 | SkinCaptureTests.LivePanels |

## Dowody i ograniczenia

W tym katalogu są editmode-20261215-222511.xml, editmode-20261216-050346.xml, playmode-20261216-051634.xml, logi testów końcowych, truck.log i budget.txt. Obejrzano porownanie.png (Boot High, kolejno przed i po clear, przed i po overcast). Cztery kamery, po cztery identyczne SHA-256 dla każdej kamery. Widoczna scena kontrolna z bryłami. Obrazy nie potwierdzają różnicy pogody ani wyglądu kart w trasie.

Lider powinien po imporcie WorldC i dodaniu sceny do konfiguracji uruchomić pod slotem pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64. G9SignalClearanceTests.WorldC_LaneClearance wymaga tej sceny (B-008). W tym projekcie brak WorldC.unity, w EditorBuildSettings tylko Boot i DrivingLab. Nie zmieniano ProjectSettings, danych świata ani buildu #12.

Zmiany względem scalonego main obejmują STATUS.md i ten raport. Pozostawiono 11 zastanych nieśledzonych .meta poza commitem.
