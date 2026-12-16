Model porównawczy po GateId (WORKING_VALUE) daje 2/2 i 4/4 na końcach tras. HEAD 630693abc zawiera c250c424d.
Po dodaniu logiki i asercji uruchom `dotnet run --project artifacts/g35-b1106-s25/proba`.
.NET PASS. Ostatnie A w trasie mieszanej daje 2/2 (WORKING_VALUE). Dodaj testy NUnit.
Następnie `git diff --check c250c424d -- game/Assets/_Project/Gameplay/GateVisitOrder.cs game/Assets/_Project/Tests/EditMode/B1106Tests.cs`.
NUnit przygotowany, Unity UNVERIFIED. GUID unikalne w Assets. Budżety 77/77.
Następnie `git diff --check 630693abc HEAD` i raport.
Raport gotowy. Lider uruchamia EditMode przy odbiorze fali. Powtórzenie offline
`dotnet run --project artifacts/g35-b1106-s25/proba`
