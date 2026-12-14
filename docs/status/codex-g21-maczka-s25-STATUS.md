B-516. Zweryfikowano zależności i dwa ślady S24. Zachować FollowLap bez próbek.
Następnie: Get-Content game/Assets/_Project/World/Runtime/Streaming/WorldStreamer.cs
Połączono cztery komponenty w FollowRoute. Opcjonalne promoteLoad i allowChunk.
Następnie: Get-Content game/Assets/_Project/Tests/PlayMode/Wave19LapContinuityTests.cs
Dodano porównanie obu odnóg i obu P1 w PlayMode.
Następnie po PHONE_RUN: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner g21-maczka-s25
