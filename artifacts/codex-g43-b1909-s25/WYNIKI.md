# B-1909 · codex-g43-b1909-s25
Baza e2bbd0c2d4 bez S38. Zakres według karty. Odbiór offline PASS.

W game/Assets/_Project dodano Gameplay/CrateDeadlineLoad.cs i Tests/EditMode/B1909Tests.cs oraz oba .meta.
W katalogu raportu są STATUS.md, proba/Program.cs, proba/proba.csproj i logi przed.log, po.log, gis.log.

Uruchom z korzenia worktree `dotnet run --project artifacts/codex-g43-b1909-s25/proba`.
SDK 10.0.404 kopiuje CargoFit.cs i CrateDeadlineLoad.cs do obj i kompiluje kopie. Brak atrap silnika i zależności Unity. Asercje konsolowe PASS.

Dane WORKING_VALUE dla firmy F i typu K, Pallets, kontrola 10 s. Kolejno C (termin 10 s, 4 szt.), a (9 s, 3), Z (9 s, 2).
Bazą porównania jest symulacja FIFO w kolejności wejścia, nie pomiar poprzedniej funkcji gry.

| Wolne na wejściu | Przydział FIFO | Przydział według terminu i ID | Zaległe przed → po | Wolne przed → po |
|---|---|---|---|---|
|3|C 3, a 0, Z 0|Z 2, a 1, C 0|5 → 2|0 → 0|
|11|C 4, a 3, Z 2|Z 2, a 3, C 4|0 → 0|2 → 2|

C jest w terminie. Null i nieznany bit dają Unknown, None daje Incompatible. W obu stanach sumy są niedostępne.
Wejście obejmuje otwarte salda dodatnie. ID zobowiązania jest unikalne w obrębie firmy i typu. Błędne dane zgłaszają ArgumentException lub klasę pochodną, przepełnienie sumy zgłasza OverflowException.
Bez księgowania, zmian UI i profilu. Testy GIS przez wgpy.cmd (budget_0221, typology_0238, world_v31, hero_bridge) dały 77 passed w 91,50 s.
Unity i EditMode UNVERIFIED zgodnie z D107. Lider uruchamia B1909Tests przy odbiorze fali 43. Bez zmian wizualnych i renderów.
