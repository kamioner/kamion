# B-1301 · Wynik offline

Gałąź codex-g37-b1301-s25, baza a0ccf72ae. Zakres według karty w zleceniu (brak BACKLOG-S32.md).

`dotnet run --project artifacts/codex-g37-b1301-s25/proba` — SDK 10.0.404, 5/5 PASS, bez zmian kolejności, obiektów dni ani identyfikatorów zdarzeń. Projekt kopiuje CashReconciliation.cs, CompanyDaySeries.cs i ShiftReserveFloor.cs do obj i kompiluje kopie. Brak atrap silnika i zależności Unity.

Dane WORKING_VALUE w PLN. Przed zmianą CompanyDaySeries.Project zwracał zamknięcia bez oceny rezerwy. Po zmianie ShiftReserveFloor.Calculate czyta wyłącznie CalculatedClosingPln i SimulationDay. Przy braku niedoboru zwraca (0, null). Remisy rozstrzyga kolejność wejścia. Wynik nie opisuje stanu w ciągu dnia.

| Rezerwa | Przed — dzień = zamknięcie | Po — niedobór | Pierwszy dzień |
|---|---|---|---|
| 50 | 1=60, 2=30, 3=30 | 20 | 2 |
| 50 | 1=50 | 0 | brak |
| 50 | pusto | 0 | brak |
| 50,02 | 8=−0,01, 7=−0,01 | 50,03 | 8 |
| 50 | 0=40 | 10 | 0 |

Pliki gry w game/Assets/_Project obejmują Gameplay/ShiftReserveFloor.cs i Tests/EditMode/B1301Tests.cs oraz oba .meta z unikalnymi GUID. Bez zmian UI, profilu i scen.
Dowody w tym katalogu obejmują [bazę](przed.log), [wynik](po.log), [budżety](budzety.log), STATUS.md, WYNIKI.md, proba/Program.cs i proba/proba.csproj.

Cztery zestawy pytest przez wgpy.cmd — 77 PASS w 168,53 s. Komenda w STATUS.md.
Unity i 5 testów NUnit EditMode UNVERIFIED. Lider uruchamia je przy zbiorczym odbiorze fali 37 (D107). Bez visual-qa i build_world.
