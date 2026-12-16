# S32 · Wynik firmy i wybór kursu

Fala 37 na bazie a0ccf72ae. Każdy model działa na danych jednej firmy i służy obu skórkom D105. Wspólne źródła w Gameplay pozostają tylko do odczytu. Integracja ekranów po osobnym odbiorze. D107 obowiązuje wszystkie karty.

| Karta | Pytanie gracza | Źródło | Nowy typ |
|---|---|---|---|
| [B-1301](../../artifacts/codex-game-triage37-s25/zadania/b1301.md) | Ile gotówki brakowało do rezerwy na koniec dnia? | CompanyDaySeries.Day | ShiftReserveFloor |
| [B-1302](../../artifacts/codex-game-triage37-s25/zadania/b1302.md) | W które dni firma osiągnęła cel zarobku? | CompanyDaySeries.Day | DayProfitTarget |
| [B-1303](../../artifacts/codex-game-triage37-s25/zadania/b1303.md) | Które kolejne dni przyniosły najwięcej pieniędzy? | CompanyDaySeries.Day | RollingEarningsPeak |
| [B-1304](../../artifacts/codex-game-triage37-s25/zadania/b1304.md) | Ile firma straciła w bieżącej serii stratnych dni? | CompanyDaySeries.Day | CompanyLossRun |
| [B-1305](../../artifacts/codex-game-triage37-s25/zadania/b1305.md) | Ile wydano na paliwo przed rozliczeniem otwartych kursów? | FuelLedger.Receipt + DeliveryLedger.Delivery | FuelExposureOpen |
| [B-1306](../../artifacts/codex-game-triage37-s25/zadania/b1306.md) | Gdzie znaleźć paragon po fragmencie numeru? | FuelLedger.Receipt | FuelReceiptLookup |
| [B-1307](../../artifacts/codex-game-triage37-s25/zadania/b1307.md) | Czy kilka paragonów dotyczy tej samej sekundy kursu? | FuelLedger.Receipt | RefuelSplitAudit |
| [B-1308](../../artifacts/codex-game-triage37-s25/zadania/b1308.md) | O ile historyczny koszt różni się od wyceny po cenie z danych? | FuelLedger.Receipt | FuelPriceVariance |
| [B-1309](../../artifacts/codex-game-triage37-s25/zadania/b1309.md) | Jak różniły się wypłaty na tej samej trasie? | DeliveryLedger.Delivery | RoutePayoutRange |
| [B-1310](../../artifacts/codex-game-triage37-s25/zadania/b1310.md) | Ile innych zleceń przyjąłem od ostatniego kursu na tej trasie? | DeliveryLedger.Delivery | RouteRepeatDistance |
| [B-1311](../../artifacts/codex-game-triage37-s25/zadania/b1311.md) | Jaka część wypłat zależy od wybranej trasy? | DeliveryLedger.Delivery | PayoutConcentration |
| [B-1312](../../artifacts/codex-game-triage37-s25/zadania/b1312.md) | Ile maksymalnie mogę wydać na paliwo przy zadanym zysku? | OfferMargin | OfferFuelCeiling |
| [B-1313](../../artifacts/codex-game-triage37-s25/zadania/b1313.md) | Ile zyskam na zamianie wybranej oferty na inną? | OfferMargin | OfferPairChoice |
| [B-1314](../../artifacts/codex-game-triage37-s25/zadania/b1314.md) | Która oferta daje największy zysk na złotówkę paliwa? | OfferMargin | OfferReturnRatio |
| [B-1315](../../artifacts/codex-game-triage37-s25/zadania/b1315.md) | O ile muszę zwiększyć budżet na paliwo, żeby poprawić wynik? | OfferMargin | OfferUpgradeCost |
