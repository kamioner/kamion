B-190 | 5f2bc53ad6adeff08e4535d66af49243697a56c5 | Release pozostawia RawThrottle i DeviceDeg. Brak Tractor4x2_TRAKT.prefab. Następnie: git diff -- game/Assets/_Project/Tests/EditMode/PcWheelInputTests.cs
Regresja A/bez HID/B/bez HID x2 i A. Następnie: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-g2-powrot-kierownicy
GIS: 77 passed in 182.55s (0:03:02). Następnie: pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 -Filter Game.Tests.PcWheelInputTests (slot heavy)
EditMode 30/31, martwa strefa osi testowej 0.25 -> 0.15625. Zmieniono bodźce na końce osi. Następnie pod heavy: pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 -Filter Game.Tests.PcWheelInputTests
fe4b77eb8 EditMode 30/31. 4/4 rozłączenia pozostawiły stan. Następnie: git diff -- game/Assets/_Project/Input/HidWheelDriverInput.cs
Release zeruje osie i kąt. Idle zeruje skręt i HandsOn. Następnie pod heavy: pwsh scripts/test.ps1 -Platform EditMode -BuildTarget Win64 -Filter Game.Tests.PcWheelInputTests
48ff1ab98 EditMode 31/31, GIS 77/77, 0/4 starych próbek. Odbiór lidera pod heavy w integracji: pwsh scripts/build-lab.ps1 -SkipAudio -BuildTarget Win64
