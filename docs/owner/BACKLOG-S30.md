# S30 · Powroty, dojazdy i wynik firmy

Propozycja fali 35 na podstawie c250c424d. Każde pytanie ma osobną kartę, istniejące źródło danych i próbę offline. Wyniki są przeznaczone dla wspólnych modeli obu skórek D105. Podłączenie widoków pozostaje osobnym zadaniem po odbiorze D107.

| Karta | Pytanie gracza | Źródło w Gameplay |
|---|---|---|
| [B-1101](../../artifacts/codex-game-triage35-s25/zadania/b1101.md) | Które powroty z listy przed wyjazdem nadal można wybrać? | `DepartureOffers.OfferIds` |
| [B-1102](../../artifacts/codex-game-triage35-s25/zadania/b1102.md) | Ile ofert zniknęło przy zamknięciu każdej rampy? | `RampWithdrawal.CoincidesWithClosure` |
| [B-1103](../../artifacts/codex-game-triage35-s25/zadania/b1103.md) | Które kursy odzyskały przypisanie do oddziału? | `UnassignedTrips.Find` |
| [B-1104](../../artifacts/codex-game-triage35-s25/zadania/b1104.md) | Ile łącznie kosztowały odchylenia od planu dojazdów? | `ApproachVariance.DifferencePln` |
| [B-1105](../../artifacts/codex-game-triage35-s25/zadania/b1105.md) | Po której najdłuższej przerwie firma wróciła do pracy? | `DeliveryAfterGap.Find` |
| [B-1106](../../artifacts/codex-game-triage35-s25/zadania/b1106.md) | Który raz trasa prowadzi przez wybraną bramę? | `GateWaypoint.GateId` |
| [B-1107](../../artifacts/codex-game-triage35-s25/zadania/b1107.md) | Na którą stronę wrócić po zmianie liczby kwitów na ekranie? | `ReceiptSelection.RestoreIndex` |
| [B-1108](../../artifacts/codex-game-triage35-s25/zadania/b1108.md) | Ile nierozpoznanych dostaw ukrywa bieżący filtr? | `OrphanFilter.Rows` |
| [B-1109](../../artifacts/codex-game-triage35-s25/zadania/b1109.md) | Czy wynik wybranego wariantu zmienił się podczas podglądu? | `OfferPreviewReturn.FindIndex` |
| [B-1110](../../artifacts/codex-game-triage35-s25/zadania/b1110.md) | Która z dwóch wycen tankowania jest tańsza? | `QuoteAvailability.Comparison` |
| [B-1111](../../artifacts/codex-game-triage35-s25/zadania/b1111.md) | Który klient właśnie uzyskał dostęp do nowych ofert? | `ClientUnlockEvidence.Remaining` |
| [B-1112](../../artifacts/codex-game-triage35-s25/zadania/b1112.md) | W których dniach firma zamknęła dobę z najniższym saldem? | `CompanyDaySeries.Day.CalculatedClosingPln` |
| [B-1113](../../artifacts/codex-game-triage35-s25/zadania/b1113.md) | Jak zmienił się wynik między dwoma okresami firmy? | `CompanyPeriodResult.CalculatedResultPln` |
| [B-1114](../../artifacts/codex-game-triage35-s25/zadania/b1114.md) | Które oferty pokrywają szacowany koszt paliwa? | `OfferMargin.FuelShortfallPln` |
| [B-1115](../../artifacts/codex-game-triage35-s25/zadania/b1115.md) | Dla których klientów wynik na godzinę jazdy był najwyższy? | `ClientDrivingEarnings.Total.PlnPerHour` |
| [B-1116](../../artifacts/codex-game-triage35-s25/zadania/b1116.md) | Przez jakie regiony kolejno prowadził ukończony kurs? | `DeliveryReceipt.Visits` |
