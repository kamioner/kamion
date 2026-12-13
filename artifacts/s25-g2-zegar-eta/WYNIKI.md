# B-168 · codex-g2-zegar-eta-s25
Baza 5f2bc53ad6adeff08e4535d66af49243697a56c5, regresja e88455826, testowano fca0ce97a.
Zmiany obejmują game/Assets/_Project/Tests/EditMode/TurnSignalAndInstrumentTests.cs i artifacts/s25-g2-zegar-eta/. Bez zmian kodu gry.
EditMode Win64 30/30, w tym 4 nowe przypadki (wcześniej 0 dla tej sekwencji), GIS 77/77. Slot heavy zwolniony.
Próba .NET przy TimeScale 1. Dane WORKING_VALUE to 30 min jazdy, kolejne kroki 60 s i stałe 601 s do celu (11 min po zaokrągleniu).
Pary zegar/ETA oczekiwane i uzyskane przed oraz po są identyczne we wszystkich 16 odczytach.

|Start i kierunek|Po jeździe|1 min od startowej kotwicy|2 min|Powtórzenie kotwicy|
|---|---|---|---|---|
|14:00 +|14:30/14:41|14:31/14:42|14:02/14:13|14:03/14:14|
|14:00 −|14:30/14:41|14:31/14:42|13:58/14:09|13:59/14:10|
|23:59 +|00:29/00:40|00:30/00:41|00:01/00:12|00:02/00:13|
|00:00 −|00:30/00:41|00:31/00:42|23:58/00:09|23:59/00:10|

Korekta o minutę zachowuje jazdę. Na progu zmiana obu wskazań wynosi −29 lub −33 min względem poprzedniego odczytu. Następny krok daje +1 min.
before.txt i after.txt zawierają start, znak, kotwicę w minutach oraz wskazania. Pomiar .NET używa GameClock i TextBuffer.AppendClock, z Math.Ceiling dla ETA. NUnit odtwarza wzór NavLayout z Mathf.CeilToInt i modulo 1440, bez wywołania UI. Dowody w edit.xml, unity-summary.log i gis.log.
UNVERIFIED — brak Tractor4x2_TRAKT.prefab i lokalnego playera. Bez próby w grze Win64, VQA High clear/overcast przed i po oraz PNG. EditMode potwierdza logikę zegara.
Lider na pełnym projekcie po sprawdzeniu PHONE_RUN i zajęciu heavy uruchamia dla obu wersji i pogód w tym samym kadrze, FOV i rozdzielczości, potem sprawdza wskazania w grze i zwalnia slot w finally.
pwsh scripts/visual-qa.ps1 -Scene <scena_kabiny> -Pc -BuildTarget Win64 -Tier High -Lighting clear -OutputDir <osobny_katalog>
