# B-1116 — kolejność regionów ukończonego kursu

Gałąź codex-g35-b1116-s25 zaczynała się na 630693abc, potomku c250c424d. DeliveryReceipt.cs zgodny z bazą. ReceiptRegionRuns.Build czyta tylko Visits, porównuje RegionId dokładnie i zwraca odcinki w kolejności przejazdu. Indeksy liczone od zera obejmują oba końce. Wynik dostępny dla obu skórek.

## Próba offline

`dotnet run --project artifacts/g35-b1116-s25/proba` (SDK 10.0.404). Projekt kopiuje DeliveryReceipt.cs, DeliveryLedger.cs i ReceiptRegionRuns.cs do obj przed kompilacją. Brak atrap silnika. Program tworzy opłaconą dostawę w pamięci w rzeczywistym Snapshot. NUnit używa tymczasowego pliku księgi.

Dane syntetyczne WORKING_VALUE. Model bazowy to bezpośrednia lista Visits z przed.log. Po zmianie po.log zawiera te same wejścia i 3/3 PASS, w tym kontrolę niezmienności wizyt.

| Przed, wizyty | Po, odcinki i etykiety krańcowe |
|---|---|
| 4 — A Start, A Most, B Port, A Meta | 3 — A 0–1 Start/Most, B 2–2 Port/Port, A 3–3 Meta/Meta |
| 2 — A Plac, B Plac | 2 — A 0–0 Plac/Plac, B 1–1 Plac/Plac |
| 0 — brak trasy | 0 — pusta lista |

Budżety przez wgpy.cmd, 77 passed w 132,30 s (budzety.log).
`cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -p no:cacheprovider -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py`

## Pliki i odbiór

- game/Assets/_Project/Gameplay/ReceiptRegionRuns.cs i .meta
- game/Assets/_Project/Tests/EditMode/B1116Tests.cs i .meta
- artifacts/g35-b1116-s25/ zawiera STATUS.md, WYNIKI.md, przed.log, po.log, budzety.log, proba/Program.cs i proba/proba.csproj.

Oba GUID unikalne w game/Assets. Bez zmian UI, profilu i scen. Unity i EditMode UNVERIFIED zgodnie z D107. Bez renderów i build_world. Lider uruchamia Game.Tests.EditMode.B1116Tests w zbiorczym odbiorze fali 35.
