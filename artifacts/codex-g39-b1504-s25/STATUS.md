B-1504, baza febbc8e81. Brak BACKLOG-S34, zakres z karty. Próba bazowa WORKING_VALUE potwierdziła Fits True → False.
Następnie sprawdź kontrakt przed dodaniem porównania — Get-Content game/Assets/_Project/Gameplay/DockEnvelope.cs
Dodano DockApproachTrend. Próba WORKING_VALUE przeszła, odległość 0,5 → 0 m, błąd 0,01 → 0,30 rad, oba Fits zgodne.
Następnie rozszerz próbę o granice i błędy oraz powtórz — dotnet run --project artifacts/codex-g39-b1504-s25/proba
