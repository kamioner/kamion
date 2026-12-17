1. Sprawdzono instrukcje i bazę 36f0a0379 (zawiera 56bd151e3). CargoFit ocenia tylko wyposażenie. Cztery przypadki WORKING_VALUE w przed.txt.
Następnie: git diff --no-index -- /dev/null game/Assets/_Project/Gameplay/ChillHandoverDelta.cs
2. Dodano wybór pary i ocenę odstępu przed temperaturą. Remis sprzecznych temperatur w ostatniej sekundzie oznacza InvalidInput.
Następnie: dotnet run --project artifacts/codex-g41-b1714-s25/proba
