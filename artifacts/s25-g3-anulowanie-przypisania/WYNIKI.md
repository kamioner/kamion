# B-192 • Anulowanie przypisania

PASS dla PlayMode i GIS. Odbiór wizualny UNVERIFIED.

Gałąź codex-g3-anulowanie-przypisania-s25. Start d1473aa3dabcb0f4f5885b72b559be119838ad41. Panel i obie klasy wejścia bez różnic względem 6da433c56. Zmiana panelu 73fc864fd. Testowany SHA df1015e481b677697b3a7a03fe65790f187e3ff3.

## Przed i po

Przed zmianą porównanie źródeł dawało 1/2 zgodnych etykiet. Backspace był poprawny, pad pokazywał „środkowy prawy”. Po zmianie 2/2 w PlayMode, w tym „środkowy prawy przycisk”. Obie nazwy formatuje ControlLabel przez DrivingActionCatalog. Ścieżki <Keyboard>/backspace i <Gamepad>/start powtórzono z StartRebind, który ma je wpisane lokalnie i leży poza zakresem zapisu. Status zachowuje zawijanie i dopasowuje font w zakresie 16–24 jak przyciski panelu.

## Próby

- PASS [PlayMode XML](playmode-20261212-051755.xml). Unity 6000.3.28f1, batchmode Win64, filtr B192Wave3Tests, PHONE_RUN nieobecny, slot heavy zwolniony w finally. 2/2, bez pominięć. Wirtualna klawiatura i pad, start na stronie klawiatury. Wiersz zmiany kamery dostał kontrolkę anulowania w pamięci. Dla klaksonu porównano monit z tym wierszem. Anulowanie dało 0 zapisów i identyczny JSON. Ponowienie przez F8 lub dolny przycisk dało 1 zapis i JSON zgodny ze zmianą tylko slotu 0 klaksonu. Bez zapisu na dysk gracza.
- PASS dla zawijania obu monitów w pasie 320 × 52 jednostki UI (szerokość WORKING_VALUE). Generator tekstu zwrócił więcej niż jeden wiersz i wysokość w tolerancji testu. Próba dotyczy pasa statusu, nie całego ekranu.
- PASS [GIS](gis.txt). 77/77 w 73,54 s przez wgpy.cmd, test_budget_0221.py, test_typology_0238.py, test_world_v31.py i test_hero_bridge.py.
- PASS git diff --check. Brak zmian ProjectSettings, Packages, asmdef.
- UNVERIFIED dla fizycznego pada, buildu i VQA przed/po High clear i overcast. Brak Tractor4x2_TRAKT.prefab w worktree, bez PNG. Przed zmianą tylko kontrola kodu.

## Pliki i odbiór

Zmieniono game/Assets/_Project/UI/InputBindingsPanel.cs i STATUS.md. Dodano game/Assets/_Project/Tests/PlayMode/B192Wave3Tests.cs z .meta i ten raport. Lider powinien sprawdzić pełny ekran na wąskim oknie z prefabem i fizycznym padem oraz obejrzeć PNG przed i po dla obu wariantów High.
