# S33 · Planowanie przewozu i powrotu z ładunkiem

Propozycja fali 38 na bazie a2b6e13f4. Każda pozycja jest samodzielną funkcją dla obu skórek D105. Dane planu dostarcza wywołujący. Bez zmian profilu, ekonomii D102 i widoków. D107 przewiduje odbiór Unity po integracji.

| Karta | Pytanie kierowcy | Odczyt | Nowy typ |
|---|---|---|---|
| [B-1401](../../artifacts/codex-game-triage38-s25/zadania/b1401.md) | Czy jedna naczepa obsłuży oba kursy? | CargoFit.Check | TrailerRoundTrip |
| [B-1402](../../artifacts/codex-game-triage38-s25/zadania/b1402.md) | Które kursy stracę po zmianie naczepy? | CargoFit.Check | TrailerSwapImpact |
| [B-1403](../../artifacts/codex-game-triage38-s25/zadania/b1403.md) | Czy po awarii mam zastępczą naczepę? | CargoFit.Check | CargoFallbackFleet |
| [B-1404](../../artifacts/codex-game-triage38-s25/zadania/b1404.md) | Jakie wyposażenie jest potrzebne na kolejnych rozładunkach? | CargoFit.Check | CargoBatchCheck |
| [B-1405](../../artifacts/codex-game-triage38-s25/zadania/b1405.md) | Które oferty odblokowałaby jedna dodatkowa cecha? | CargoFit.Check | CargoUpgradeReach |
| [B-1406](../../artifacts/codex-game-triage38-s25/zadania/b1406.md) | Ile dolać, by wrócić z rezerwą? | FuelQuote.Calculate | FuelReserveTarget |
| [B-1407](../../artifacts/codex-game-triage38-s25/zadania/b1407.md) | Gdzie najpóźniej mogę zatankować? | FuelQuote.Calculate | FuelLastSafeStop |
| [B-1408](../../artifacts/codex-game-triage38-s25/zadania/b1408.md) | Na którym odcinku zabraknie paliwa? | FuelQuote.Calculate | FuelPlanReplay |
| [B-1409](../../artifacts/codex-game-triage38-s25/zadania/b1409.md) | Ile paliwa mogę zużyć na objazd po tankowaniu? | FuelQuote.Calculate | FuelDetourLimit |
| [B-1410](../../artifacts/codex-game-triage38-s25/zadania/b1410.md) | Co się zmieniło od wyceny przy dystrybutorze? | FuelQuote.Calculate | FuelOrderRevision |
| [B-1411](../../artifacts/codex-game-triage38-s25/zadania/b1411.md) | Jak wrócić z ładunkiem przez jedną firmę? | BackhaulIndex.Find | ViaDepotBackhaul |
| [B-1412](../../artifacts/codex-game-triage38-s25/zadania/b1412.md) | Skąd najbliżej odebrać ładunek do bazy? | BackhaulIndex.Find | BackhaulPickupRadius |
| [B-1413](../../artifacts/codex-game-triage38-s25/zadania/b1413.md) | Czy zdążę na załadunek po dostawie? | BackhaulIndex.Find | BackhaulClosingWindow |
| [B-1414](../../artifacts/codex-game-triage38-s25/zadania/b1414.md) | Które powroty zabiorę aktualną naczepą? | BackhaulIndex.Find + CargoFit.Check | BackhaulCargoFilter |
| [B-1415](../../artifacts/codex-game-triage38-s25/zadania/b1415.md) | Jak długo mogę zostać u odbiorcy bez utraty powrotu? | BackhaulIndex.Find | BackhaulDepartureSlack |
