# B-10114 | codex-g125-b10114-s25 · HandballGoalieBond (kaucje za komplety bramkarskie)

Gałąź `codex-g125-b10114-s25`. Tylko 4 pliki w repo: `game/Assets/_Project/Gameplay/HandballGoalieBond.cs` (+`.meta`, GUID `ca99b6b5aa254b0090e502105b5ad004`) i `game/Assets/_Project/Tests/EditMode/B10114Tests.cs` (+`.meta`, GUID `a1519a5b31584cdb8b9b278af6e1e02a`). Oba GUID-y występują dokładnie raz w śledzonych `*.meta` w `game/Assets`, pełny skan duplikatów pusty (`guid.log`). ProjectSettings/Packages/asmdef nietknięte; Unity nieuruchamiany (D107); brak zmian w Data/, świecie, UI.

## SHA kodu (sha256.txt)
- `game/Assets/_Project/Gameplay/HandballGoalieBond.cs` — `168038640646493b47b6c76346e9ce9047e61a2f00374d37b374e63d63f7f275`
- `game/Assets/_Project/Tests/EditMode/B10114Tests.cs` — `3b1ad55a63077d27e8946a9c942adf6a73e5d7a9227468a42318482c60ba6f28`
- `game/Assets/_Project/Gameplay/HandballGoalieBond.cs.meta` — `ac620a65987605a10d8be477f7b9cc9199457ab1842813af60b44f5af35af1fb`
- `game/Assets/_Project/Tests/EditMode/B10114Tests.cs.meta` — `2bb811d7a4e6fdd437eefd1c8c2bf9a0e8a1095550ba95163d94747ecb853ce5`
- kopie w `proba/` identyczne (cmp MATCH, sha256.txt): `proba/CargoFit.cs` = `4fa1a2227879b8e47793cab1c7c4b1cf966fd2a088d20435b695762da90da174` (= sha `game/Assets/_Project/Gameplay/CargoFit.cs`), `proba/HandballGoalieBond.cs` = `16803864…`
- `proba/Program.cs` — `3f49ae83642ff3e32e66eb739acf4fa0e13298082465ce82dce6685a946b9443`

## Model (czysty C#, `Game.Gameplay`, typy pomocnicze zagnieżdżone)
`HandballGoalieBond.Evaluate(CargoFit.Feature? declared, long settleMinute, IReadOnlyList<ManifestEntry> manifest, IReadOnlyList<KitEvent> events)` → `Result`.
- Werdykt `CargoFit.Check(CargoFit.Feature.Pallets, declared)` liczony PRZED walidacją; `Unknown`/`Incompatible` → `Outcome.FitBlocked` z werdykiem i `MissingFeatures`, `Output = null` (niewykonalność bez wyniku).
- Rozliczenie w oknie `[0, SettleMinute]` — zwrot dokładnie w chwili rozliczenia jest uwzględniany (włącznie); zdarzenia późniejsze są ignorowane przy rozliczeniu (`EventsIgnored`), ale walidowane strukturalnie.
- Kaucje w groszach (PLN, D102) z manifestu per model kompletu: wydany komplet = kaucja zatrzymana (`RetainedGrosze`); zwrócony = `WithheldGrosze = min(koszt uszkodzenia, kaucja kompletu)` + `ReleasedGrosze = kaucja − potrącenie`. Ponowny zwrot kompletu odrzucany jako `InvalidData`.
- Zachowanie sumy sprawdzane per komplet i w sumie: `released + retained + withheld == suma kaucji wydanych` (`SumConserved`, a w razie przepełnienia `long` przy sumowaniu → `InvalidData`).
- `InvalidData` (błędne dane, `Output = null`): kolekcja null, ujemna minuta rozliczenia, błędne/zduplikowane ID ordinal (modele, zdarzenia, komplety), kaucja <= 0, ujemna minuta/koszt zdarzenia, niezdefiniowany `EventKind`, wydanie nieznanego modelu, zwrot nieznanego kompletu, zwrot przed wydaniem w oknie, ponowny zwrot, przepełnienie sum kaucji.
- Kolejność zdarzeń zachowana (sortowanie stabilne po minucie, remisy w kolejności wejścia); wyniki sortowane ordinal po `KitId`. Wejście nie jest modyfikowane. Czas w ciągłych całkowitych minutach symulacji, kwoty w groszach. Dane scenariusza fikcyjne, wartości `WORKING_VALUE`.

## Odbiór D107 — testy i próba offline
Pełna nazwa klasy: `Game.Tests.EditMode.B10114Tests`, 7 przypadków NUnit EditMode (`B10114Tests.cs`):
1. `TypicalSettlementReleasesAndRetainsDeposits` — dokładny wynik typowy (rozliczenie @180: 3 komplety, kaucje 190000, zwolnione 107000, zatrzymane 75000, potrącone 8000 groszy, 5 zdarzeń przyjętych / 2 odrzuconych po oknie).
2. `EdgeDamageExceedsSingleKitDepositClampsWithholding` — próba graniczna: koszt 120000 > kaucja 50000 oraz `long.MaxValue` → potrącenie docięte do kaucji kompletu, suma zachowana.
3. `SettlementWindowIncludesSettleMinuteAndIgnoresLaterEvents` — okno włączne do chwili rozliczenia.
4. `CargoFitVerdictsRunBeforeValidation` — trzy werdykty (Unknown: null i bit 8; Incompatible: None i Refrigeration z `Missing=[Pallets]`) bez wyniku; Compatible z pustymi danymi idzie dalej.
5. `RejectsInvalidIdsReferencesRangesDuplicatesAndOverflow` — 23 warianty błędnych danych (w tym ponowny zwrot, zwrot przed wydaniem, przepełnienie `long`).
6. `SumIsConservedPerKitAndInTotal` — zachowanie sumy per komplet i w sumie.
7. `RepeatedCallsAreDeterministicAndDoNotMutateInputs` — powtarzalność, wejście niezmienione.

Komendy (z katalogu worktree, .NET SDK 10.0.404, C# 9, NUnit 3.14.0 z cache NuGet):
~~~powershell
dotnet run --project artifacts/codex-g125-b10114-s25/proba -c Release     # offline.log
dotnet build artifacts/codex-g125-b10114-s25/CompileTests.csproj -c Release # build.log
MSYS_NO_PATHCONV=1 cmd /c "C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd" -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py  # gis.log
~~~

## Wyniki przed / po
- Przed: model i testy B-10114 nie istniały (`git ls-files | grep -i goaliebond` → pusto); pytest GIS baseline 77/77 PASS.
- Po: `offline.log` — `PASS total assertions: 251` (exit 0; równoważne asercje na kopiach `CargoFit.cs` + `HandballGoalieBond.cs` w `proba/`, 7 sekcji jak w NUnit: typowy, graniczna, okno, 3 werdykty CargoFit, 23 błędne dane, suma, powtarzalność). `build.log` — kompilacja `Game.Tests.EditMode.B10114Tests` (7 przypadków) vs nunit.framework 3.14.0: **0 błędów, 0 ostrzeżeń**. `gis.log` — **77 passed in 204.36s** (zielone, bez zmian GIS).
- Liczba asercji offline: 251; przypadków NUnit: 7.
- Unity EditMode: **UNVERIFIED** — do zbiorczego odbioru fali z XML (D107): `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64`, szukać 7 przypadków `Game.Tests.EditMode.B10114Tests`.

## Co nie zostało zrobione
- Nie uruchomiono Unity ani build_world (decyzja właściciela 16.12 / D107); testy EditMode napisane, uruchomi je odbiór fali. Brak integracji z grą (osobny odbiór), brak zmian UI/skórek/świata/KTL/zapisu gry (zakres karty B-10114, D102).
- Brak wizualnej pętli QA (karta czysto logiczna, brak zmian wizualnych).

## Dla lidera
- `git merge --no-ff codex-g125-b10114-s25`, potem zbiorczy EditMode `pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64` (szukać 7 przypadków `Game.Tests.EditMode.B10114Tests`; Unity UNVERIFIED do odbioru fali).
