49e99845a — model cab-driver 1920×1080 potwierdza lukę L na nawrocie. Brak prefabu, VQA UNVERIFIED.
Następnie: rg -n ClearedByBlade game/Assets/_Project/Rendering/Shaders/TruckGlass.shader
Korekta L w shaderze. Nawrót +68,45 → −9,00 px, minimum wytarcia 0,609 dla 101 punktów. Prawe pole bez zmian.
Następnie: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-g2-luk-piora
GIS exit 0, log gis.txt.
Następnie: pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 -Filter Game.Tests.TruckCabGlassTierTests
EditMode Win64 4 PASS, 2 pominięte (brak TRAKT), 0 błędów. Zwolniono heavy. Brak zmian ustawień.
Następnie: git diff --check 49e99845a HEAD
Raport i dowody gotowe. Odbiór na prefabie u lidera pod heavy.
Następnie: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-g2-luk-piora
