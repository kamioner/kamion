Baza c7ffdd4826dd. 81 grafów, 861 nazw, braki U+0022 U+0027 U+00FC w obu zestawach. B-193 bez numerów ADR.
Dalej: Get-Content game/Assets/_Project/UI/Navigation/NavText.cs
Dodano 6 znaków na zestaw oraz regresję PlayMode. Pomiar po zmianie w after.txt.
Dalej: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-g2-glify-nawigacji
GIS exit 0. Dalej: pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter NavGlyphCoverageTests
PlayMode Win64 6/6, GIS 77/77. Raport częściowy, brak prefabu. Slot zwolniony.
Lider po sprawdzeniu PHONE_RUN: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-g2-glify-nawigacji
