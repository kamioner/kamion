49e99845a: wyizolowana arytmetyka Sample, 1,22 km / 64 s, luka 3 s traci 40 m i 2 s. B-167 bez odsyłaczy ADR.
Dalej: Get-Content game/Assets/_Project/Tests/PlayMode/CabScreensTests.cs
Dodano profil i próbę luki, pauzy, cofnięcia i resetu. Wynik sondy bez zmian.
Dalej: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-g2-licznik-trasy
GIS exit=0, zob. gis.log
Dalej: pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter Game.Tests.CabScreensTests
PlayMode bez grafiki 12/14, nowe 3/3. Dwa błędy testów obrazu.
Dalej: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-g2-licznik-trasy
GPU 14/14. Player exit 3, brak prefabu. VQA UNVERIFIED. Ustawienia przywrócone.
Dalej: Get-Content artifacts/s25-g2-licznik-trasy/WYNIKI.md
