# B-167 — przebieg i czas jazdy
Gałąź codex-g2-licznik-trasy-s25, baza 49e99845a490cd856d6cfcef67fd4998707821a0, testy 71bbf4ba2.
Zmiany w game/Assets/_Project/Tests/PlayMode/CabScreensTests.cs oraz artifacts/s25-g2-licznik-trasy/. Kod gry i paliwo bez zmian.
Profil syntetyczny WORKING_VALUE obejmuje 60 s przy 20 m/s, 8 s postoju i 4 s przy −5 m/s. Całka modułu prędkości daje 1220 m i 64 s jazdy.
Przed i po dodaniu testów sonda wybranych linii arytmetyki Sample (probe.ps1, przed.txt, po.txt) dała identyczne wyniki.
| Odczyt | Trip przed i po [km] | Przyrost licznika [km] | Jazda [s] |
|---|---:|---:|---:|
| 0,125 s | 1,2199999999999886 | 1,2200000006705523 | 64 |
| 1 s | 1,2200000000000002 | 1,2199999993899837 | 64 |
Odczyty domykają stałe odcinki. Test nie zakłada odtworzenia zmian prędkości między odczytami.
Luka 3 s przy 20 m/s daje 20 z 60 m i 1 z 3 s. Test utrwala stratę 40 m i 2 s. Powtórzenie i cofnięcie czasu dodają zero, następne 0,5 s daje 10 m. Nowe źródło startuje bez przyrostu.
PlayMode Win64 z grafiką 14/14 (gpu.xml), w tym 3/3 nowe. Bez grafiki 12/14 (play.xml), zawiodły obraz deski i mapa nocna. GIS 77/77 (gis.log).
Player StandaloneWindows64 z filtrem Game.Tests.CabScreensTests.Trip_ UNVERIFIED. Build zakończony kodem 3, brak Tractor4x2_TRAKT (unity.txt). Przywrócono ProjectSettings.asset.
VQA High clear i overcast przed i po UNVERIFIED z powodu braku prefabu. Bez PNG. Odbiór na pełnym projekcie u lidera.
Po odtworzeniu prefabu i sprawdzeniu PHONE_RUN lider zajmuje slot poleceniem `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-g2-licznik-trasy`.
Pod slotem ponowić próbę playera oraz dla każdej wersji i pogody uruchomić `pwsh scripts/visual-qa.ps1 -Scene WorldC -Pc -BuildTarget Win64 -Tier High -Lighting clear -OutputDir artifacts/s25-g2-licznik-trasy/przed-clear` z osobnymi katalogami. W finally zwolnić slot przez -Release.
