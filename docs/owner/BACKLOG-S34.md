# S34 · Postój, wjazd na plac i ustawienie naczepy

Fala 39 na bazie febbc8e81. Każdy wiersz to niezależna funkcja C# dla obu skórek D105. Dane podaje wywołujący. Bez zmian widoków, ruchu AI, map i rozliczeń. D107 przewiduje testy offline oraz wspólny odbiór Unity po integracji.

| Karta | Pytanie kierowcy | Odczyt | Nowy typ |
|---|---|---|---|
| [B-1501](../../artifacts/codex-game-triage39-s25/zadania/b1501.md) | Ile miejsca zostało przy każdej krawędzi rampy? | DockEnvelope.Fits | DockEdgeClearance |
| [B-1502](../../artifacts/codex-game-triage39-s25/zadania/b1502.md) | Czy wystarczy przesunąć naczepę bez skręcania? | DockEnvelope.Fits | DockCenterCorrection |
| [B-1503](../../artifacts/codex-game-triage39-s25/zadania/b1503.md) | Od kiedy naczepa pozostaje w obrysie? | DockEnvelope.Fits | DockHoldWindow |
| [B-1504](../../artifacts/codex-game-triage39-s25/zadania/b1504.md) | Czy ostatnia korekta poprawiła ustawienie? | DockEnvelope.Fits | DockApproachTrend |
| [B-1505](../../artifacts/codex-game-triage39-s25/zadania/b1505.md) | Przy której rampie faktycznie stoi naczepa? | DockEnvelope.Fits | DockFootprintMatch |
| [B-1506](../../artifacts/codex-game-triage39-s25/zadania/b1506.md) | Jakiego wymiaru brakuje na postoju? | TruckBayFit.Fits | BayShortfall |
| [B-1507](../../artifacts/codex-game-triage39-s25/zadania/b1507.md) | Które wolne miejsce pozostawi duże zatoki innym? | TruckBayFit.Fits | BayBestUse |
| [B-1508](../../artifacts/codex-game-triage39-s25/zadania/b1508.md) | Gdzie zaparkują dwa zestawy jednocześnie? | TruckBayFit.Fits | BaySharedStop |
| [B-1509](../../artifacts/codex-game-triage39-s25/zadania/b1509.md) | Kto straci możliwość postoju po zamknięciu zatok? | TruckBayFit.Fits | BayClosureImpact |
| [B-1510](../../artifacts/codex-game-triage39-s25/zadania/b1510.md) | Gdzie na trasie zabraknie miejsca na przerwę? | TruckBayFit.Fits | BayRouteCoverage |
| [B-1511](../../artifacts/codex-game-triage39-s25/zadania/b1511.md) | Czy kierowca podjechał pod właściwą bramę? | GateWaypoint.TryCreate | GateArrivalCheck |
| [B-1512](../../artifacts/codex-game-triage39-s25/zadania/b1512.md) | Od którego przystanku zmieniła się trasa? | GateWaypoint.TryCreate | GatePlanDivergence |
| [B-1513](../../artifacts/codex-game-triage39-s25/zadania/b1513.md) | Które kolejne dostawy można obsłużyć przy jednej bramie? | GateWaypoint.TryCreate | GateStopRuns |
| [B-1514](../../artifacts/codex-game-triage39-s25/zadania/b1514.md) | Kiedy znów wrócę do tej firmy i którą bramą? | GateWaypoint.TryCreate | GateReturnLookup |
| [B-1515](../../artifacts/codex-game-triage39-s25/zadania/b1515.md) | Czy po aktualizacji przesunął się punkt wjazdu? | GateWaypoint.TryCreate | GatePositionRevision |
