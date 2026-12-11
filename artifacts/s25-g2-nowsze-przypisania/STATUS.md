49e99845a490: próba plikowa .NET 42 → 1 → 1, utrata 3 pól. Dodano regresje EditMode.
Następnie po poprawce: pwsh artifacts/s25-g2-nowsze-przypisania/probe.ps1 after
Po zmianie 42 → 42 → 42, oba overrides zgodne, 3 pola zachowane.
Następnie: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-g2-nowsze-przypisania
