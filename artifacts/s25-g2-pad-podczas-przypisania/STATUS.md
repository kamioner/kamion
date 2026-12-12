5f2bc53ad6ad B-189: brak reakcji na odłączenie w StartRebind, timeout 10 s. Dodano 3 testy przed poprawką. Brak prefabu TRAKT.
Dalej: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-g2-pad-podczas-przypisania
Przed 5eb5dc90f: GIS 77/77, PlayMode 1/3, callback 0, panel aktywny. Dodano anulowanie po utracie ostatniego pada i odpięcie nasłuchu w Finish.
Dalej po zajęciu slotu: pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter Game.Tests.RebindDisconnectTests
88f9a64fd PlayMode 2/3. Anulowanie OK, po QueueStateEvent i natychmiastowym Complete pozostało buttonNorth. Test izoluje zapis przez AddCandidate.
Dalej po zajęciu slotu: pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter Game.Tests.RebindDisconnectTests
d039583ea PlayMode 3/3 z AddCandidate. Slot zwolniony. Odbiór sprzętowy i VQA UNVERIFIED.
Lider pod heavy: pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter Game.Tests.RebindDisconnectTests
