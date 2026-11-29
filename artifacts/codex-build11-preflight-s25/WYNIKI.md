# Build #11 — preflight statyczny

**Wynik.** Procedura po poprawkach jest gotowa do przekazania liderowi. Sprawdzony punkt odniesienia to main 3d49d2bdd, odczytany przez Git. Gałąź zadania to codex-build11-preflight-s25. Bramka kompletności scen pozostaje do wykonania po reimporcie w projekcie budującym.

## Ważne znaleziska

- **Kompletność świata.** W main katalog d67-full rozwija się do 54 regionów. Lokalny check-build-scenes.py z opcjami --require-tiles --require-high zwrócił exit 1. W worktree było 0/54 scen każdego z czterech typów: Low, Low Tile, High i High Tile. Przed buildem po falach 16–17 wymagane jest 54/54 w każdej kolumnie i exit 0. Brak High Tile przy obecnym Low Tile może cofnąć streaming PC High/Ultra do treści Low.
- **Tożsamość playera.** measure.ps1 wybierał w razie braku oczekiwanego EXE najnowszy folder o pasującej wersji. Usunąłem ten fallback. Tryb Build oblicza ścieżkę przed wywołaniem Unity i przekazuje ten sam plik do pakowania i pomiarów. Osobna seria może jawnie wskazać -Exe. Błąd kontroli paczki zatrzymuje sekwencję.
- **Zajęcie slotu.** measure.ps1 i build-windows.ps1 mogły kontynuować po nieudanym -Acquire. Teraz błąd zatrzymuje krok. build-windows.ps1 sprawdza slot przed usunięciem poprzedniego katalogu wyjściowego. Wspólny -Slot korzysta z puli unity, zgodnie z implementacją i ADR 0261. vqa-accept.ps1 używa heavy, sprawdza PHONE_RUN i sam weryfikuje świeżość oczekiwanych PNG.
- **Pomiar klasy II.** rq_mirror_main=0 wyłącza próg minimalnej rozdzielczości klasy II. Oba lusterka dalej się renderują. Zmieniłem identyfikatory przebiegów na ab-mirror-floor-on/off i odpowiedniki bez limitu FPS. Przebiegi z kabiny wymuszają cam=cab, a stan okienek i szkieł IV lider ustawia przed serią. Dla osobnej izolacji kosztu renderowania lusterek istnieje rq_mirror_off=1.
- **Zmiany z 28.11 w odbiorze.** README obejmuje atlas albedo 4096 × 1024 tylko w Ultra, dolne szkła klasy IV włączone domyślnie z opcją wyłączenia, przypisania dostępne w Boot oraz klakson z klawiatury i HUD. ADR 0023 potwierdza bias 2/1/1/0 w Low/Medium/High/Ultra dla grupy TreeImpostorAlbedo. Oczekiwana szerokość największego mipu atlasów źródłowych 4096 px to odpowiednio 1024/2048/2048/4096 px. Sceny High dostarczają treść dla Ultra.

## Drobne znaleziska

- Wznowienie pomija przebieg dopiero po zapisaniu pc-report.json. Dla nowego buildu lub innej konfiguracji użyj osobnego -OutDir. W podsumowaniu sprawdź werdykty INVALID i MISSING_REPORT oraz tożsamość buildu w pc-metrics-meta.json.
- README miał instrukcję startu po fali 14, przykłady z niecytowanymi znacznikami podstawienia i odwołanie do Kamion-DrivingLab.cmd. Poprawiłem kolejność i przykłady. Plac jest w Boot i pod -scene DrivingLab. Instrukcje porównań z wynikami dawnych fal pozostają jako kontekst historyczny.
- Potwierdzono parametry -Slot, -SlotOwner i -Regions dla build-windows.ps1 oraz -Scene, -BuildTarget Win64, -Tier High, -Pc, -Neighbours none, -Lighting clear|overcast, -Cameras i -OutputDir dla visual-qa.ps1. Nazwa sceny High dla trzech regionów odbioru zgadza się z importerem. Zamiana podkreśleń na łączniki w WorldSceneBuilder wyjaśnia nazwy plików PNG walidowane przez vqa-accept.ps1.
- Potwierdzono Game.Editor.Setup.TruckAssetBuilder.BuildBatch, manifesty kabiny i nadwozia, prefab Tractor4x2_TRAKT.prefab oraz opcjonalne Game.World.Import.WorldTruckInstaller.InstallBatch ograniczone do WorldC. cab-lod0.ps1 -Require przeszedł. Lokalny FBX ważył 17 644 652 B. Regeneracja i import FBX pozostają do przebiegu lidera.

## Liczby i dowody

| Kontrola | Wynik |
|---|---|
| Parser PowerShell, każdy z measure.ps1, vqa-accept.ps1 i build-windows.ps1 | 0 → 0 błędów |
| Plan pomiarów | 34 → 34 przebiegi domyślne, 40 z -IncludeUncappedAB |
| Przebiegi z jawnym cam=cab | 0 → 8 domyślnie, 10 z -IncludeUncappedAB |
| Kamery w main | 6/6 odbioru i 10/10 statycznych kamer pomiarowych w danych, 1/1 dodatkowa edge-north tworzona przez WorldSceneBuilder |
| Punkty route_s | 4/4 mieszczą się w długości tras w main. Sprawdź w logach playera rzeczywisty punkt startu i aktywną kamerę po falach 16–17 |
| Bramki GIS | 62/62, 73,88 s przez wgpy.cmd |

Dowody obok raportu: static-checks.txt, measure-whatif.txt, measure-dry-run-uncapped.txt i gis-tests.txt. Bez uruchamiania Unity, buildu, importu, renderów i playera. Wyniki FPS, VRAM, odsłuch i PNG przed/po są do potwierdzenia przez lidera oraz właściciela.

## Lista kontrolna właściciela

1. Uruchom `Kamion-okno.cmd`. Zapisz `gitSha` i `contentHash` z `build-id.json` oraz sprzęt i sterownik użyte do odbioru.
2. W Boot otwórz **Ustawienia → Sterowanie → Przypisania klawiszy i pada…** przed wejściem do jazdy. Zmień jedno przypisanie klawiatury na wolny klawisz. Jeśli masz pad, zmień też jedno jego przypisanie.
3. Zamknij panel, uruchom ponownie player, wróć do przypisań i potwierdź zapis. Wejdź na **DrivingLab — plac testowy**, sprawdź zmienione akcje w jeździe i przywróć wcześniejsze przypisania.
4. W High, w widoku Cab, otwórz **Ustawienia → Lusterka**. Na świeżym profilu sprawdź domyślnie włączone **Dolne szkła (klasa IV)**. Przy włączonych okienkach (`L`) obejrzyj oba dolne szkła i oba główne.
5. Wyłącz **Dolne szkła (klasa IV)**. Sprawdź podgląd, kliknij **Zastosuj** i wróć do kabiny. Oba dolne okienka znikają, a przy spojrzeniu na dolne szkła 3D pozostaje materiał bazowy. Sprawdź, że główne lusterka i kamera cofania (`V`) nadal działają.
6. Uruchom player ponownie i sprawdź, że wyłączenie się zapisało. Włącz dolne szkła i kliknij **Zastosuj**. Oba dolne obrazy powinny wrócić.
7. Na placu krótko naciśnij i przytrzymaj `K`, potem powtórz myszą na przycisku klaksonu HUD PC (jeśli potrzeba, przełącz na kamerę zewnętrzną `C`). Zwolnij przycisk także po przeciągnięciu kursora poza niego. Potwierdź minimum krótkiego sygnału, ciągły ton przy przytrzymaniu i wyciszenie po puszczeniu. Po powrocie z pauzy klakson ma być cichy, dopóki nie wciśniesz go ponownie.
8. Porównaj ten sam zalesiony kadr w dwóch startach playera `-scene dk65-07 -qacam drive-kozince -lighting clear -tier High` oraz `-scene dk65-07 -qacam drive-kozince -lighting clear -tier Ultra`, z tą samą rozdzielczością. Obejrzyj dalekie korony oraz zapisz VRAM i ustawienia obu prób. Oczekiwany największy mip albedo atlasów źródłowych 4096 × 1024 na PC to 2048 × 512 w High i 4096 × 1024 w Ultra. Rozdzielczość mipu potwierdź danymi z audytu tekstur, jeśli dostępne. Oględziny służą ocenie obrazu.
9. Przejedź odcinek z lasem na `dk65-07` w High i Ultra. Obserwuj przeskoki LOD, migotanie koron i zacięcia przy doczytywaniu.
10. Na placu odsłuchaj wycieraczki na sucho i z `-rq_wet 1`. Sprawdź szuranie w rytmie ramion i dźwięk parkowania.
11. Powtórz kilka lekkich dohamowań i przejazd z naczepą po nierównej nawierzchni. Zapisz wynik odsłuchu według tabeli poniżej.
12. Otwórz pary High clear i overcast z odbioru Tykocina, Knyszyna-W i Kozinców. Zapisz `PASS`/`FAIL` z nazwą kadru, a dla błędu w jeździe dołącz zrzut i log playera.

## Przekazanie liderowi

Zmiany w artifacts/build11-s25/README.md, artifacts/build11-s25/measure.ps1, scripts/build-windows.ps1 i STATUS.md. Odbiór vqa-accept.ps1 oraz kod TruckAssetBuilder sprawdziłem statycznie.

Po przejrzeniu zmian z gałęzi i reimporcie fal 16–17 zacznij od kontroli scen w checkoucie budującym.

~~~powershell
uv run --no-project python scripts/check-build-scenes.py --regions d67-full --require-tiles --require-high
~~~

Po exit 0 wykonaj kroki z README. Fazę before wykonaj na zachowanej bazie High. Fazę after wykonaj po reimporcie #11. Przejrzyj 12 kadrów z każdej fazy. Po buildzie możesz powtórzyć kontrolę scen z opcją --log wskazującą log tego buildu, aby potwierdzić sceny w paczce.
