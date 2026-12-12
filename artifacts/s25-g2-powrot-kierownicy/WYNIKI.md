# B-190 · Odłączenie kierownicy pod obciążeniem

Gałąź codex-g2-powrot-kierownicy-s25. Start 5f2bc53ad6adeff08e4535d66af49243697a56c5. Regresja fe4b77eb8, poprawka 48ff1ab98.

## Wynik

W game/Assets/_Project/Input/HidWheelDriverInput.cs metoda Release zeruje odczyty osi i kąt urządzenia, a Idle zeruje skręt i HandsOn w buforze miksera. Gaz przekazywany do jazdy i SteerActive były już neutralne. Próba nie wykazała niezamierzonego przyspieszenia.

W game/Assets/_Project/Tests/EditMode/PcWheelInputTests.cs test HidWheel_UnplugUnderLoad_RebindsOnlyCurrentProfile symuluje dwa joysticki Input System. Bodźce i kalibracja są syntetyczne (WORKING_VALUE). Dwa cykle A → brak → B → brak, na końcu powrót A. B zamienia osie gazu i hamulca. Dla tej samej wartości surowej 1 gaz B wynosi 0,5, po powrocie A wynosi 1. Przy podłączeniu B gaz 0, hamulec 1. Przytrzymana łopatka daje jeden impuls. Po Dispose usunięcie urządzenia nie ustawia flagi m_DevicesDirty, co sprawdza brak pozostawionej subskrypcji.

| Pomiar | Przed | Po |
|---|---:|---:|
| EditMode Win64 | 30/31 | 31/31 |
| GIS, cztery wskazane pliki | 77/77 | 77/77 |
| Próbki bez HID z pozostałością stanu | 4/4 | 0/4 |
| Skręt / HandsOn | 1 / true | 0 / false |
| Surowy gaz / kąt | 1 / 450° | 0 / 0° |
| Gaz / hamulec / sprzęgło / impuls bez HID | 0/0/0/0 | 0/0/0/0 |

## Dowody

Pełne próbki i profile zawierają tests/editmode-20261212-062732.xml oraz tests/editmode-20261212-083218.xml. Odpowiednie logi Unity w logs/, GIS w gis.log i gis-after.log. Wstępny przebieg 032610 zatrzymał się na martwej strefie joysticka (0,25 → 0,15625). Oba porównywane przebiegi używają poprawionego testu z końcami osi.

## Odbiór lidera

UNVERIFIED — fizyczny HID, jazda na DrivingLab w playerze Win64 oraz PNG przed i po dla High clear i overcast. W worktree brak Tractor4x2_TRAKT.prefab i Kamion.exe. Regeneracja placu zapisuje scenę i prefaby poza dozwolonym zakresem. Brak PNG do oceny.

Następna komenda w projekcie integracyjnym po sprawdzeniu PHONE_RUN i zajęciu heavy, jeśli nadal brakuje prefabu:

    pwsh scripts/build-lab.ps1 -SkipAudio -BuildTarget Win64

Na kompletnym projekcie powtórzyć cykle na placu w playerze i wykonać visual-qa dla obu rewizji przy tym samym kadrze, FOV i rozdzielczości. Zwolnić slot w finally.
