# B-1308 — różnica kosztów paliwa

PASS offline (.NET SDK 10.0.404). Gałąź codex-g37-b1308-s25 zaczynała się na a2b6e13f4, potomku a0ccf72ae. Pliki zależności próby nie różniły się między tymi rewizjami.

Wywołanie `FuelPriceVariance.Calculate(snapshot.Costs, currentSettings.FuelPricePerLitre)` wymaga aktualnego odczytu ustawień od wywołującego. Każdy wiersz zachowuje oryginalny paragon i różnicę w PLN. Suma obejmuje wszystkie wiersze bez zaokrąglania. Cena musi być dodatnia.

## Porównanie WORKING_VALUE

Model bazowy zwracał koszty, bez pola różnicy. Po obliczeniu koszty pozostały bez zmian. Wszystkie paragony mają ten sam czas symulacji.

| Litry × PLN/l | Cena odniesienia | Koszt przed i po (PLN) | Różnice po (PLN) | Suma różnic (PLN) |
|---|---:|---:|---|---:|
| brak | 5 | 0 | brak | 0 |
| 2 × 6 | 5 | 12 | +2 | +2 |
| 2 × 6 | 6 | 12 | 0 | 0 |
| 2 × 6, 1,25 × 4,99, 1 × 5 | 5 | 23,2375 | +2, −0,0125, 0 | +1,9875 |

Z katalogu worktree uruchom `dotnet run --project artifacts/codex-g37-b1308-s25/proba`. Log bazowy [przed.log](przed.log) pochodzi z b34c10f58. Log [po.log](po.log) zawiera też powtórzenie bazowych asercji. Sprawdzono kolejność, tożsamość paragonów i niezmienność sumy kosztów.

## Pliki i ograniczenia

- game/Assets/_Project/Gameplay/FuelPriceVariance.cs oraz .meta
- game/Assets/_Project/Tests/EditMode/B1308Tests.cs oraz .meta
- artifacts/codex-g37-b1308-s25/ zawiera STATUS.md, WYNIKI.md, oba logi i proba/{proba.csproj,Program.cs,UnityStubs.cs}.

MSBuild kopiuje do obj źródła FuelPriceVariance, FuelLedger (w tym EconomySettings), DeliveryLedger, DeliveryReceipt i RefuelVolume. Atrapami są atrybut SerializeField oraz Application, Resources, TextAsset i JsonUtility. Próba dostarcza cenę bezpośrednio. Wywołanie atrap odczytu zgłosi wyjątek. Nie sprawdzano ładowania JSON, zapisu profilu ani integracji widoków. Bez zmian UI i GIS, bez visual-qa i testów budżetowych GIS.

Unity **UNVERIFIED** zgodnie z D107. Lider uruchamia B1308Tests w zbiorczym EditMode fali 37.
