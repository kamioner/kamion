# B-156 · Skan ofert na postoju

Gałąź codex-g2-skan-na-postoju-s25, baza 5f2bc53ad6adeff08e4535d66af49243697a56c5. Test ea15a09b9, pomiar 61cb6bcdc, poprawka deb0b6b15, PlayMode e0f6e40ab.

PlayMode Win64 w edytorze 12/12, w tym test najwyżej jednego odcinka na krok. GIS 77/77. Skan i wybór porównują pozycję z początkiem skanu, najkrótszy kąt przez północ, ten sam kafel i dokładne limity. CanStartJob nadal sprawdza promień odbioru i zestaw przy wyborze.

| Próba | Przed, kroki / ID ofert | Po, kroki / ID ofert |
|---|---|---|
| Kontrola | 3 / scan-a, scan-b | 3 / scan-a, scan-b |
| Drgania przez północ | 2 / brak | 3 / scan-a, scan-b |
| Odjazd o 1 m | 2 / brak | 2 / brak |
| Obrót o 1,040° | 2 / brak | 2 / brak |
| Zmiana kafla bez zmiany współrzędnych | 3 / scan-a, scan-b | 2 / brak |
| Zmiana WeightCt o 1 | 2 / brak | 2 / brak |

Zero ponowień w każdym przebiegu. Dwie oferty po jednym odcinku, trzeci krok zamyka iterator. W przerwanym skanie utworzono jeden plan i usunięto go. Zwykłe ID w PlayMode to tykocin, monki, s8, wasilkow.

Przed i po offline przez replay.ps1 na metodach z pliku gry, z zastępczym iteratorem i uproszczonym GPS. Po zmianie dodatkowo PlayMode z NavTrip.PlanOffers na syntetycznej drodze i podmienioną fabryką ofert. Test wywołuje warunek ponownego użycia, nie pełne StartTrip z rzeczywistym ładunkiem. Syntetyczny postój 359,96° → 0,04° → 359,9°, przesunięcia ±(12, −9) mm. Zmierzono 0,015000467 m i 0,08001709° względem startu. Progi 0,02 m i 0,1° to WORKING_VALUE zaokrąglone w górę z zapasem na próbki. Rzeczywiste drgania pojazdu UNVERIFIED.

StandaloneWindows64 UNVERIFIED. Próba budowy playera testowego zakończona kodem 3 przed testami, brak Tractor4x2_TRAKT. VQA High clear/overcast przed i po oraz inspekcja PNG UNVERIFIED z powodu braku prefabu. Sloty zwolnione, ustawienia przywrócone.

## Pliki i dowody

- game/Assets/_Project/Gameplay/NavStreamFollower.cs
- game/Assets/_Project/Tests/PlayMode/NavStreamFollowTests.cs
- artifacts/s25-g2-skan-na-postoju/ — STATUS.md, WYNIKI.md, replay.ps1, replay.log, gis.log, playmode.log, tests/playmode-20261212-032802.xml, unity-trace.log, player-failure.log.

## Następny krok lidera

W pełnym projekcie z prefabem ponowić próbę playera, zarejestrować realny postój i wykonać VQA High clear/overcast na obu SHA w tym samym kadrze.

    $root='C:/Users/matma/Documents/Claude/kamion'
    $a='artifacts/s25-g2-skan-na-postoju'
    New-Item -ItemType Directory -Force $a | Out-Null
    $owner='s25-g2-skan-na-postoju'; $env:KAMION_ARTIFACTS_DIR=(Resolve-Path $a).Path
    while(Test-Path "$root/artifacts/locks/PHONE_RUN"){Start-Sleep -Seconds 60}
    pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
    if($LASTEXITCODE){throw 'slot'}
    try {
    while(Test-Path "$root/artifacts/locks/PHONE_RUN"){Start-Sleep -Seconds 60}
    if(Test-Path game/Temp/UnityLockfile){throw 'UnityLockfile'}
    . ./scripts/env.ps1
    $d=$env:KAMION_ARTIFACTS_DIR
    Invoke-UnityBatch -LogFile "$d/player.log" -NoQuit -BuildTarget Win64 -Arguments @('-runTests','-testPlatform','StandaloneWindows64','-testResults',"$d/player.xml",'-testFilter','Game.Tests.NavStreamFollowTests.OfferScanTracksItsOriginalPose','-buildPlayerPath',"$d/Win64")
    } finally {
    pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner
    git diff --quiet -- game/ProjectSettings/QualitySettings.asset
    if($LASTEXITCODE -eq 1){git checkout -- game/ProjectSettings/QualitySettings.asset}
    git diff --name-only
    }
