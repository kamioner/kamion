# B-2004 · Czy trzeba powtórzyć ważenie?

Baza e2bbd0c2d4 bez BACKLOG-S39. Zakres według karty. Wszystkie dane scenariuszy to WORKING_VALUE, masy w gramach. Różnica = netto odbioru − netto nadania. Ponowne ważenie tylko gdy moduł różnicy przekracza tolerancję.

## Porównanie

W przed.log (commit 5899b2220) CargoFit ocenia wyłącznie deklarację. W po.log sprawdzono identyczne wejścia w tej samej kolejności. Nadanie 1200/200 brutto/tara dla wszystkich sześciu prób.

| Deklaracja | Odbiór | Limit | Przed | Po | Netto nadanie → odbiór | Różnica |
|---|---|---:|---|---|---|---:|
| null | 1250/300 | 49 | Unknown | Unknown | — | — |
| None | 1250/300 | 49 | Incompatible | Incompatible | — | — |
| Pallets | 1250/300 | 49 | Compatible | Reweigh | 1000 → 950 | −50 |
| Pallets | 1250/300 | 50 | Compatible | WithinTolerance | 1000 → 950 | −50 |
| Pallets | 1351/300 | 50 | Compatible | Reweigh | 1000 → 1051 | +51 |
| Pallets | 299/300 | 50 | Compatible | InvalidInput | — | — |

## Weryfikacja offline

`dotnet run --project artifacts/codex-g44-b2004-s25/proba`

SDK 10.0.404, po.log kończy się PASS 17/17. proba/proba.csproj kopiuje rzeczywiste CargoFit.cs i ReceiptWeightDrift.cs do obj przed kompilacją z kontrolą przepełnień. Bez atrap silnika i zależności Unity. proba/Program.cs porównuje wszystkie pola z oczekiwaniami. Dodatkowo sprawdza skrajne long, błędne tary i limit, równe netto, flagi oraz pierwszeństwo deklaracji. Walidacja ogranicza oba netto do zakresu od zera do long.MaxValue, więc moduł różnicy mieści się w long.

Przez wgpy.cmd wykonano pytest dla test_budget_0221.py, test_typology_0238.py, test_world_v31.py i test_hero_bridge.py. Wynik w budget.log wynosi 77/77.

## Pliki i odbiór

- game/Assets/_Project/Gameplay/ReceiptWeightDrift.cs oraz .meta
- game/Assets/_Project/Tests/EditMode/B2004Tests.cs oraz .meta
- W katalogu raportu STATUS.md, WYNIKI.md, trzy logi oraz źródła próby wymienione powyżej.

Oba GUID unikalne w game/Assets. Jeden wynik dla jednej dostawy, bez ID, czasu, księgowania i integracji widoków. Bez zmian CargoFit. Unity i visual-qa UNVERIFIED zgodnie z D107. Lider uruchamia B2004Tests (4 metody) przy odbiorze fali.
