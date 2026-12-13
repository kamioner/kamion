B-305 | a70abda28 | Snapshot udostępnia Payment (decimal?), brak kwitu. Dwa kursy rozróżnia GUID.
Dalej: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g15-kwit-s25
Dodaj kwit według GUID ze Snapshot. Przed zmianą GIS 77 PASS, oba rendery przerwane (błąd 112).
Dalej: Get-Content game/Assets/_Project/Gameplay/DeliveryReceipt.cs
Sprawdź kwotę, zero, oczekiwanie, obcy GUID, ponowienie i trwałość pliku.
Dalej: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g15-kwit-s25
