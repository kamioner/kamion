Baza 5f2bc53ad6adeff08e4535d66af49243697a56c5. B-156 nadal występuje. Test 6 wariantów z syntetycznym GPS, brak Tractor4x2_TRAKT.
Następnie: git diff --check HEAD~1 HEAD
GIS 77/77. Replay przed: drgania kasują ID w kroku 2, kafel zachowuje 2 ID.
Następnie: pwsh -NoProfile -File artifacts/s25-g2-skan-na-postoju/replay.ps1
Tolerancje WORKING_VALUE 0,02 m i 0,1 stopnia, stała baza i ten sam kafel. Replay po w replay.log.
Następnie: pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-g2-skan-na-postoju
PlayMode Win64 12/12, 0 pominiętych. Slot zwolniony, brak zmian ProjectSettings.
Następnie: pwsh scripts/unity-slot.ps1 -Status -Pool heavy
StandaloneWindows64 kod 3, brak prefabu. Ustawienia przywrócone. Raport gotowy.
Następnie w pełnym projekcie: pwsh scripts/unity-slot.ps1 -Status -Pool heavy
Uzupełniono ścieżki komendy lidera.
Kontrola: git diff --check 5f2bc53ad HEAD
