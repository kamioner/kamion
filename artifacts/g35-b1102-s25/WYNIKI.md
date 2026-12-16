# B-1102 · codex-g35-b1102-s25

Offline PASS. Polecenie z katalogu worktree w SDK 10.0.404

`dotnet run --project artifacts/g35-b1102-s25/proba`

Projekt proba/proba.csproj kopiuje do obj rzeczywiste BackhaulIndex.cs, RampWithdrawal.cs i RampLossGroups.cs. Bez atrap silnika. Zależności na starcie 630693abc zgodne z c250c424d. Dane syntetyczne WORKING_VALUE w proba/Program.cs.

Przed ([log](przed.log)) z trasy D → B zniknęły A–G. Po dodaniu kopii A i D za indeksem było 9 obserwacji, w tym 4 true, 2 false i 3 null. Źródło nie grupowało wyników.
Po ([log](po.log)) na identycznych obserwacjach R1 ma 2 oferty (A, B), R4 ma 1 (E). R2 pozostała otwarta, R5 pozostała zamknięta. D bez stanu końcowego i G bez mapowania występują po razie osobno. Puste wejście daje puste kolekcje. To zbieżność czasowa, bez ustalania przyczyny.

Nowe pliki pod game/Assets/_Project to Gameplay/RampLossGroups.cs i Tests/EditMode/B1102Tests.cs wraz z .meta. Oba GUID unikalne w Assets. W katalogu raportu są także STATUS.md, projekt próby i oba logi.

Zakres to jedno porównanie dla jednej firmy. Bez integracji widoków, zmian profilu i scen. Bez GIS, buildów i visual QA. Unity UNVERIFIED według D107. Lider uruchamia Game.Tests.EditMode.B1102Tests zbiorczo przy odbiorze fali 35.
