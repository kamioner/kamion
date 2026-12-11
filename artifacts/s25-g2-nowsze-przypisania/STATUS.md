49e99845a490: próba plikowa .NET 42 → 1 → 1, utrata 3 pól. Dodano regresje EditMode.
Następnie po poprawce: pwsh artifacts/s25-g2-nowsze-przypisania/probe.ps1 after
Po zmianie 42 → 42 → 42, oba overrides zgodne, 3 pola zachowane.
Następnie: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-g2-nowsze-przypisania
Porównanie System.Text.Json: 6 → 9 kluczy, zmienia się tylko keySteerScale. Oczekiwanie w kolejce heavy.
Następnie: pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 -Filter Game.Tests.FutureBindingsTests
