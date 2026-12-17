# B-1713 · ChillLotHistory

Offline PASS. Start 36f0a0379 zawiera 56bd151e3. SDK 10.0.404, C# 9, bez atrap silnika. Projekt kopiuje rzeczywiste CargoFit.cs i ChillLotHistory.cs do obj/copy przed kompilacją.

`dotnet run --project artifacts/codex-g41-b1713-s25/proba`

Dane WORKING_VALUE w sekundach symulacji. Alarm X [10,20). C/Y [11,14), B/X [15,25), A/X [0,10), B/X [8,12).

| Deklaracja | Przed (CargoFit, przed.log, 60b0ae961) | Po (po.log) |
|---|---|---|
| null | Unknown, brak obliczeń | Unknown, pusta lista |
| None | Incompatible, brak obliczeń | Incompatible, pusta lista |
| Refrigeration | Compatible, brak obliczeń | Compatible, A 0 s, B 7 s, C 0 s |

A wyładowano na początku alarmu. B ma 2 + 5 s. C była w innej komorze. 4/4 grupy asercji PASS, w tym long.MaxValue, sąsiednie alarmy, błędne dane i kolejność. Testy budżetowe przez wgpy.cmd (komenda w STATUS.md) 77/77 PASS, budzet.log. GUID sprawdzone w Assets.

Model przyjmuje gotowe alarmy, bez odtwarzania ich z temperatur. Wynik obejmuje ID występujące w pobytach, w porządku ordinal. Czasy nieujemne, przedziały niepuste. Pobyty jednego ID muszą być rozłączne także przy zmianie komory. Alarmy muszą być rozłączne w obrębie komory. Naruszenia przy Compatible zgłaszają ArgumentException lub jej podtyp. Bez integracji widoków, profilu i scen.

Dodano game/Assets/_Project/Gameplay/ChillLotHistory.cs i game/Assets/_Project/Tests/EditMode/B1713Tests.cs wraz z .meta. W katalogu raportu są STATUS.md, WYNIKI.md, przed.log, po.log, budzet.log, proba/Program.cs i proba/proba.csproj.

Unity UNVERIFIED (D107). Lider uruchamia Game.Tests.EditMode.B1713Tests podczas odbioru fali. Bez visual-qa i PNG, brak zmian wizualnych.
