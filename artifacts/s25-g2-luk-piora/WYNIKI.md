# B-141 · Lewe pióro i granica wytarcia

**Próba numeryczna PASS. Odbiór kabiny UNVERIFIED.** Gałąź codex-g2-luk-piora-s25, baza 49e99845a490cd856d6cfcef67fd4998707821a0, przypadek ec5466749, korekta b16afd384, GIS 136e9ed99, EditMode f605e9f8b.

Jedyny zmieniony plik gry to game/Assets/_Project/Rendering/Shaders/TruckGlass.shader. W ClearedByBlade lewy promień zewnętrzny uwzględnia rzut sztywnej gumy na zakrzywioną szybę. Dla u równego znormalizowanemu kątowi punktu przyrost kwadratu promienia wynosi 0,085u + 0,046u² m². Przy końcu łuku korekta narożnika dochodzi do 3° na odcinku 0,10 m² od starej granicy. To authored_overrides WORKING_VALUE dla oka kierowcy, dobrane do całej krawędzi gumy. Bez zmiany prawego pola, zegara WiperDrive, czasu napełniania i pamięci postoju. Korekta zależy od miejsca na szybie, pozostaje po zatrzymaniu.

## Odległość środka końca gumy od konturu wytarcia 50% [px]

Dodatnia oznacza punkt poza pasem, ujemna wewnątrz. Każde pióro względem własnego pola.

| Faza | L przed | L po | P przed | P po |
|---|---:|---:|---:|---:|
| Park po powrocie | +7,62 | +7,38 | +6,02 | +6,02 |
| 0,25 | +23,33 | −3,20 | +7,91 | +7,91 |
| 0,50 | +68,45 | −9,00 | +6,80 | +6,80 |

Maksimum bezwzględne L 68,45 → 9,00 px, P 7,91 → 7,91 px. Na nawrocie minimum dla 101 próbek na szerokości lewej gumy wzrosło z 0 do 0,609. Pozostaje odchylenie w miejscu parkowania na przecięciu dwóch miękkich granic. Prawe pióro kontrolne bez korekty.

[Przed](przed.png) · [Po](po.png) · [Dane przed](przed.txt) · [Dane po](po.txt). Obejrzane arkusze obliczeniowe 2×, góra L, dół P, kolumny jak kolejne wiersze tabeli. Żółty obrys stopki, czerwony środek, jasne pole wytarte. Model cab-driver 1920×1080, pionowy FOV 70°, pochylenie 6°, deszcz 1, Fast 0,8 s. Prawy park po przedłużeniu rzutu poza kadr (x≈2065). Siatka 0,5 px, odległość do najbliższej próbki przeciwnej klasy, dokładność próbkowania około 1 px. Błąd względem rzeczywistego FBX i renderu UNVERIFIED. Model wykorzystuje gładką koronę R10 zamiast triangulacji, bez zasłaniania przez kabinę.

Odtworzenie w katalogu worktree przez C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd artifacts/s25-g2-luk-piora/probe.py z --before i bez. [Skrypt](probe.py) odtwarza body.py, geom.py i osie a6_export.py, odczytuje współczynniki shadera i sprawdza próg na nawrocie. Współrzędne rzutu spoczynkowego L w metrach wyniosły (0,05835, 0,13212) i (0,85053, 0,14737) wobec k_LeftStart (0,05822, 0,13212) i k_LeftTip (0,84908, 0,14737). Różnica do 1,45 mm nie wyjaśnia przesunięcia perspektywicznego o 61,79 mm na nawrocie. Dlatego pozostawiono kalibrację spoczynkową.

## Kontrole i odbiór

[GIS](gis.txt) 77/77. [EditMode Win64](editmode-20261212-030034.xml) 4 PASS, 0 błędów, 2 pominięte przez brak Tractor4x2_TRAKT.prefab. [Konsola](editmode.txt) i [wyciąg z logu Unity](unity-extract.log). git diff --check czysty. STATUS.md zawiera przebieg prac. Brak zmian ProjectSettings. Brak VQA clear/overcast przed i po oraz próby funkcjonalnej samodzielnego Win64, historii po wyłączeniu i kosztu GPU — UNVERIFIED. Próba offline nie wykonuje HLSL.

Lider po wygenerowaniu TRAKT w projekcie odbiorowym powinien powtórzyć na bazie i po zmianie z oddzielnymi katalogami wyjściowymi. Po sprawdzeniu PHONE_RUN i zajęciu heavy uruchomić poniższą komendę także dla clear i faz 0 oraz 0.25, następnie zwolnić slot w finally.

    pwsh scripts/visual-qa.ps1 -Scene DrivingLab -Pc -BuildTarget Win64 -Tier High -Cameras cab-driver -Width 1920 -Height 1080 -Lighting overcast -Rq rq_wet=1,rq_glassdbg=4 -WiperPhase 0.5 -OutputDir artifacts/s25-g2-luk-piora/po-overcast-050

W playerze Win64 sprawdzić klawiszem U pełen cykl i stopniowy powrót wody po zatrzymaniu.

    .\Kamion.exe -scene DrivingLab -cam cab -tier High -lighting overcast -rq_wet 1 -screen-fullscreen 0 -screen-width 1920 -screen-height 1080
