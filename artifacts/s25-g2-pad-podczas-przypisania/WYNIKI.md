# B-189 · Odłączenie pada
Gałąź codex-g2-pad-podczas-przypisania-s25, baza 5f2bc53ad6adeff08e4535d66af49243697a56c5.

W game/Assets/_Project/Input/DrivingActions.cs nasłuch zmian urządzeń trwa tylko podczas przypisywania pada. Utrata ostatniego włączonego pada anuluje operację. Obie ścieżki zakończenia odpinają nasłuch przed odtworzeniem mapy i powiadomieniem panelu. InputBindingsPanel.cs bez zmian. Dodano game/Assets/_Project/Tests/PlayMode/RebindDisconnectTests.cs i .meta oraz STATUS.md, WYNIKI.md i dowody w tym katalogu.

| PlayMode w edytorze, Win64 | Wynik | Dowód |
| --- | --- | --- |
| 5eb5dc90f przed | 1/3, po usunięciu ostatniego pada 0 wywołań, panel nadal nasłuchuje | before.xml |
| 88f9a64fd poprawka | 2/3, 1 anulowanie, po QueueStateEvent i natychmiastowym Complete pozostało buttonNorth | after.xml |
| d039583ea zmieniona próba zapisu | 3/3, AddCandidate i Complete z buttonSouth, 1 zapis | retry.xml |

Wirtualne pady, panel bez renderowania. Usunięcie pierwszego z dwóch zachowuje operację. Po ostatnim mapa wraca, buttonNorth pozostaje i liczba zapisów wynosi 0. Po zamknięciu i ponownym wejściu z nowym padem zmienia się ścieżka. Nasłuch klawiatury trwa do zamknięcia panelu. Test liczy wywołania zapisu w pamięci. GIS 77/77 w 150,96 s przed zmianą kodu (gis.log). Wycinki logów Unity w unity.txt.

UNVERIFIED — przyczyna nieudanego przechwycenia zdarzenia w after.xml, automatyczny wybór po fizycznym naciśnięciu, Backspace, jazda i zapis na dysku w samodzielnym Win64. VQA High clear/overcast przed i po oraz PNG pominięte z powodu braku Tractor4x2_TRAKT.prefab.

Lider po sprawdzeniu PHONE_RUN i zajęciu heavy może powtórzyć:
    pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter Game.Tests.RebindDisconnectTests
Zwolnić slot w finally. W pełnym projekcie wykonać VQA i na Win64 odłączyć kolejno dwa pady, wrócić do jazdy, podłączyć pad, przypisać przycisk i sprawdzić po ponownym otwarciu. Przy nasłuchu klawiatury odłączyć pad i anulować Backspace.
