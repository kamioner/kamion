# S31 · Planowanie kursów i kontrola wydatków

Propozycja fali 36 na bazie 630693abc. W S30 wszystkie pozycje mają karty. Poniższe wyniki mogą zasilać obie skórki D105. Podłączenie widoków pozostaje poza falą.

| Karta | Pytanie gracza | Źródło w Gameplay |
|---|---|---|
| [B-1201](../../artifacts/codex-game-triage36-s25/zadania/b1201.md) | Jak długo firma pracowała bez dnia przerwy? | `CompanyDaySeries.Day` |
| [B-1202](../../artifacts/codex-game-triage36-s25/zadania/b1202.md) | Ile firma straciła od wcześniejszego szczytu salda? | `CompanyDaySeries.Day` |
| [B-1203](../../artifacts/codex-game-triage36-s25/zadania/b1203.md) | Za które dni brakuje potwierdzenia salda? | `CompanyDaySeries.Day` |
| [B-1204](../../artifacts/codex-game-triage36-s25/zadania/b1204.md) | Ile czasu minęło między tankowaniami? | `FuelLedger.Receipt` |
| [B-1205](../../artifacts/codex-game-triage36-s25/zadania/b1205.md) | Ile paliwa kupiono przed północą i po niej? | `FuelLedger.Receipt` |
| [B-1206](../../artifacts/codex-game-triage36-s25/zadania/b1206.md) | Który zakup przekroczył budżet na paliwo? | `FuelLedger.Receipt` |
| [B-1207](../../artifacts/codex-game-triage36-s25/zadania/b1207.md) | Na które kursy wystarczy gotówki przed wypłatą? | `OfferMargin` |
| [B-1208](../../artifacts/codex-game-triage36-s25/zadania/b1208.md) | Które oferty dają więcej zysku bez większego wydatku na paliwo? | `OfferMargin` |
| [B-1209](../../artifacts/codex-game-triage36-s25/zadania/b1209.md) | Jaki może być udział pustych kilometrów przy lukach pomiaru? | `EmptyMileage` |
| [B-1210](../../artifacts/codex-game-triage36-s25/zadania/b1210.md) | Po ilu innych regionach wrócę do wybranego regionu na śladzie kursu? | `DeliveryReceipt.Visit` |
| [B-1211](../../artifacts/codex-game-triage36-s25/zadania/b1211.md) | Gdzie na tej samej posesji zmieniam bramę? | `GateWaypoint` |
| [B-1212](../../artifacts/codex-game-triage36-s25/zadania/b1212.md) | Do których klientów brakuje najmniej dostaw? | `ClientUnlockEvidence` |
| [B-1213](../../artifacts/codex-game-triage36-s25/zadania/b1213.md) | Na których trasach czekają nierozliczone kursy? | `DeliveryLedger.Snapshot` |
| [B-1214](../../artifacts/codex-game-triage36-s25/zadania/b1214.md) | Po którym kursie odrobiłem stratę na początku zmiany? | `TripNetSummary` |
| [B-1215](../../artifacts/codex-game-triage36-s25/zadania/b1215.md) | Który z zapisanych powrotów mogę wybrać jako zastępstwo? | `DepartureOffers` |
