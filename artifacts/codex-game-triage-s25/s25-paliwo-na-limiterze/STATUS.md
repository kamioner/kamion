# Status B-142

- Baza `bdc76a220c6270f2b9350eff128a2486370025db` = lokalny main na starcie. Przejrzano ADR 0020, 0082 i 0261. Pula heavy 5/5, przygotowanie pomiaru offline na kodzie źródłowym.
- Następna komenda odbiorowa: `pwsh scripts/unity-slot.ps1 -Status -Pool heavy`.
- Próba offline na rzeczywistym solverze i CabDisplaySource z bazy: 90 km/h, factor=0, bieg 12, sprzęgło=1, LastLoad=0 → 2,4 l/h i 0,040000 l/60 s. Szczegóły w `offline-before.log`.
- Następna komenda pomiarowa po zmianie: `dotnet run --project "$env:TEMP/kamion-B142-offline/B142.csproj" -- game/Assets/_Project/Vehicle/Physics/Definitions/Data after`.
