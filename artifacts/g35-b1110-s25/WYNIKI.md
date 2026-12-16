# B-1110 — PASS offline
Gałąź codex-g35-b1110-s25 od 630693abc. Cztery zależności zgodne z c250c424d.
`dotnet run --project artifacts/g35-b1110-s25/proba` (SDK 10.0.404) — 6/6 PASS.
proba/proba.csproj kopiuje do obj rzeczywiste RefuelVolume, FuelQuote, QuoteArchive, QuoteAvailability i QuoteCostDirection. Bez atrap silnika. Asercje w proba/Program.cs.
Dane WORKING_VALUE, zbiornik 100 l, początkowo pusty, wersja null. Logi [przed](przed.log) i [po](po.log).

| Pierwsza / druga (l × PLN/l) | Przed, delta PLN lub Message | Po |
|---|---|---|
| 10×6 / 10×6,0001 | +0,001 | FirstCheaper |
| 10×6,0001 / 10×6 | −0,001 | SecondCheaper |
| 10×6 / 12×5 | 0 | Tie |
| brak / 10×6 | Brakuje pierwszej wyceny. | Unavailable, ten sam Message |
| 10×6 / brak | Brakuje drugiej wyceny. | Unavailable, ten sam Message |
| brak / brak | Brakuje obu wycen. | Unavailable, ten sam Message |

Dodano game/Assets/_Project/Gameplay/QuoteCostDirection.cs i game/Assets/_Project/Tests/EditMode/B1110Tests.cs z plikami .meta. GetCostDirection() rozszerza QuoteAvailability dla obu skórek bez zmian źródła i UI.
[Budżety](budzet.log) — 77/77 PASS przez wgpy.cmd, komenda w STATUS.md z dodatkowym `--basetemp=artifacts/g35-b1110-s25/pytest-tmp`.
Unity i visual QA UNVERIFIED (D107). Lider uruchamia trzy testy NUnit EditMode w odbiorze fali.
