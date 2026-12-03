# B-079 — przyczepność i hamowanie na mokrym

## Nastawy i źródła

`sμ` i `sRR` to mnożniki szczytowej przyczepności opony i oporu toczenia względem suchego asfaltu. Kolumny μ i Crr są iloczynami nastaw DrivingLab i wartości nominalnych opony ciągnika 315/80 R22.5 (0,80 i 0,0055). Stanowią parametry wejściowe modelu przed korektą obciążenia i obliczeniem sił podczas poślizgu.

| Nawierzchnia | Runner sμ / sRR | DrivingLab sμ / sRR | DrivingLab μ / Crr | Status nastawy i źródło porównawcze |
|---|---:|---:|---:|---|
| Asfalt suchy | 1,00 / 1,00 | 1,00 / 1,00 | 0,800 / 0,00550 | Punkt odniesienia modelu, `WORKING_VALUE`. |
| Asfalt mokry | 0,625 / 1,05 | 0,625 / 1,05 | 0,500 / 0,005775 | `WORKING_VALUE`, dane projektu i scenariusz mokry. |
| Kostka | 0,90 / 1,20 | 0,85 / 1,30 | 0,680 / 0,00715 | `WORKING_VALUE`, kalibracja ciężarowa `UNVERIFIED`. Próby granitu po polerowaniu używają m.in. wahadła brytyjskiego. Kostka, spoiny i stan powierzchni wymagają własnej próby pełnowymiarowej. [Badanie mikrotekstury i poślizgu granitu](https://www.sciencedirect.com/science/article/pii/S0043164814001926) |
| Żwir | 0,75 / 1,60 | 0,70 / 3,00 | 0,560 / 0,01650 | `WORKING_VALUE`, kalibracja ciężarowa `UNVERIFIED`. Raport hamowania pojazdów kopalnianych podaje 0,60–0,67 g po korekcie spadku w wybranych próbach poślizgu na suchym, zagęszczonym kruszywie. [Pomiary archiwalne CDC, s. 123 raportu](https://stacks.cdc.gov/view/cdc/234446/cdc_234446_DS1.pdf#page=126) |
| Trawa | 0,60 / 2,20 | 0,55 / 5,00 | 0,440 / 0,02750 | `WORKING_VALUE`, kalibracja ciężarowa `UNVERIFIED`. Dla auta osobowego w próbie z zablokowanymi kołami od 40 km/h zmierzono 0,21–0,38 na sucho i 0,17–0,24 na mokro, zależnie od roślinności. [Cenek, Jamieson i McLarin, tab. 4](https://saferroadsconference.com/wp-content/uploads/2016/05/Peter-Cenek-Frictional-Characteristics-Roadside-Grass-Types.pdf#page=6) |
| Żwir luzem na wyspie | Próba `lab_grass` jako zastępnik | 0,55 / 5,00 przez `Grass` | 0,440 / 0,02750 | Klasa zastępcza wg ADR 0082, `WORKING_VALUE`. Własna para dla płytkiej warstwy żwiru oraz opór toczenia w tej lokalizacji `UNVERIFIED`. [Próby Jehu i Lakera, RRL LR 264](https://trid.trb.org/View/108974) |

### Żwir luzem

`ring-centre` w `bialystok-industrial-c` ma `fill: gravel`. `plantings.py` eksportuje kolizję jako `collision_grass`, a importer przypisuje klasę `Grass`. Próba `grass_lab` reprezentuje ten sam zestaw współczynników na płaskiej płycie. Geometria kopca i obrzeża wyspy wymaga osobnego przejazdu. Zagęszczona droga żwirowa i cienka warstwa luźnego kruszywa mają różne warunki kontaktu. Głębokie łoża ratunkowe z LR 264 (45,7 cm, 0,45–0,60 g bez hamulca przy 48 km/h dla badanych kruszyw) pokazują wpływ składu i kształtu ziarna. Do wyznaczenia Crr wyspy potrzebny jest osobny wybieg z udokumentowaną grubością i zagęszczeniem oraz korektą nachylenia. Pomiary wybiegu i hamowania opony ciężarowej są `UNVERIFIED`. [Próby Jehu i Lakera, RRL LR 264](https://trid.trb.org/View/108974)

## Próby offline

Punkt wyjścia to `brake_80_0_wet_noabs_comb.json`: płasko, 80 km/h w chwili inicjalizacji, bieg 11, 0,5 s wybiegu, pełny hamulec, dt 0,01 s i 4 podkroki. Kierowca testowy wykonuje skrypt `timeline` ze stałym położeniem kierownicy. Drugi przebieg w tej samej konfiguracji uruchamia fazę hamowania `StraightRunPilot` po wybiegu, z jego korektą toru. Próby powtórzono dla solo, pustego zestawu i 40 t, z ABS wyłączonym lub włączonym jednocześnie w ciągniku i naczepie. MFDD policzono między pierwszymi próbkami przy 0,8 i 0,1 prędkości wejściowej. Droga kończy się przy |v| < 0,05 m/s. Poślizg to maksimum |κ| po wszystkich końcach osi od pierwszego kroku hamowania do zatrzymania, z końcowym pikiem przy małej prędkości.

| 40 t, ABS włączony | Droga runner → DrivingLab [m] | MFDD runner → DrivingLab [m/s²] | Maks. \|κ\| runner → DrivingLab |
|---|---:|---:|---:|
| Kostka | 42,71 → 44,19 | 6,57 → 6,30 | 0,257 → 0,343 |
| Żwir | 48,72 → 51,52 | 5,56 → 5,15 | 0,347 → 0,385 |
| Trawa | 58,72 → 62,63 | 4,47 → 4,10 | 0,404 → 0,396 |

Porównanie korzysta z jednego solvera. Profil DrivingLab pochodzi bezpośrednio z `SurfaceTable`, a wynik pokazuje łączny efekt zmiany obu mnożników. Prędkość przy rozpoczęciu hamowania dla tych sześciu przebiegów wyniosła 79,46–79,79 km/h. Dla kontroli na suchym asfalcie z ABS zestaw 40 t uzyskał 41,38 m i 6,88 m/s².

| Mokry, 40 t | Wejście [km/h] | Droga kierowca / pilot [m] | MFDD kierowca / pilot [m/s²] | Maks. \|κ\| kierowca / pilot |
|---|---:|---:|---:|---:|
| ABS wyłączony | 79,81 | 82,00 / 82,00 | 3,03 / 3,03 | 1,000 / 1,000 |
| ABS włączony | 79,81 | 56,83 / 56,83 | 4,66 / 4,66 | 0,397 / 0,398 |

Bez ABS pomiary obu sterowań są równe w rozdzielczości zapisu CSV we wszystkich trzech wariantach masy. Z ABS największa różnica w drodze wyniosła 0,0001 m w eksporcie, przy 40 t. Włączenie ABS skróciło drogę zestawu 40 t o 25,16 m w tej próbie mokrej. Pasma z pierwotnego scenariusza mokrego bez ABS zachowano. Pomiary pozostałych podłoży są diagnostyczne, a ich terenowe pasma akceptacji pozostają `UNVERIFIED`.

## Odtworzenie i odbiór Win64

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tests/physics/b079_grip.py artifacts/codex-b079-grip-s25
```

Wyniki są w `pomiary.csv`, surowe prędkości, pozycje i poślizgi poszczególnych kół w `raw/*.csv`. Plansze `przed.png` i `po.png` pokazują przejście z historycznych parametrów runnera na wartości używane przez DrivingLab w tym samym runnerze. `mokry-noabs.png` i `mokry-abs.png` nakładają przebiegi obu sterowań.

Po przebudowie #12 lider zajmuje slot heavy. W Win64 uruchamia `pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter StraightRunAutopilotTests`. Następnie odtwarza próbę wg wzorca `Brake_80_0_Dry_Abs` z `CombinationLabTests` na długiej płaskiej kolizji z `GroundSurface.kind = WetAsphalt` i świeżą instancją dla każdego pomiaru. Ustawia 80 km/h oraz bieg 11, zostawia 0,5 s wybiegu, w próbie pary bez ABS wyłącza `AbsEnabled` w obu członach, zachowuje EBS. Porównuje bezpośrednią komendę z `StraightRunPilot.BeginBraking` i `Step` przy dt 0,01 s, zapisując telemetrię do zatrzymania. Ten sam przebieg z ABS i klasami `Cobbles`, `Gravel`, `Grass` pozwala porównać adapter z kolumnami DrivingLab. Wygenerowane pola na placu służą do kontroli wizualnej, a pomiar wymaga jednolitej nawierzchni na całej drodze zestawu.

Pod tym samym slotem lider zachowuje kadry przed scaleniem i powtarza po scaleniu dla `clear` i `overcast`: `pwsh scripts/visual-qa.ps1 -Scene DrivingLab -BuildTarget Win64 -Pc -Tier High -Lighting <pogoda> -Cameras 'lab-surfaces,lab-straight' -OutputDir <katalog>`. Następnie ogląda PNG i zwalnia slot. Odbiór Unity `UNVERIFIED`. Lista kafli do redo z B-079 jest pusta. Przy kolejnej zmianie klasy wyspy do punktowej kontroli służy `bialystok-industrial-c` (Rondo Bieżeństwa, override `ring-centre`).

## Runda 2 · źródła dla luźnego żwiru wyspy

| Wielkość | Dane porównawcze | Status dla `ring-centre` |
|---|---|---|
| μ | Hamernik i in. wykonali 96 prób zatrzymania na drodze z mieszanką żwiru i soli oraz bez niej, z ABS i bez ABS. Maksymalne i średnie opóźnienie malało u wszystkich czterech lekkich pojazdów. Abstrakt nie podaje wartości μ opony ciężarowej. [SAE 2006-01-1676](https://saemobilus.sae.org/papers/quantifying-effects-surface-debris-vehicle-deceleration-rate-anti-lock-brake-systems-2006-01-1676) | `UNVERIFIED`. Do identyfikacji szczytu μ potrzebny jest pomiar siły wzdłużnej i nacisku względem poślizgu na znanym podłożu. |
| Crr | Noreland oszacował ze zdarzeń wybiegu ciężarówek leśnych średnio 0,013 na drogach żwirowych przy 0°C, z obserwowanym zakresem 0,01–0,03. Autor wskazuje na małą liczbę próbek na żwirze i niepewność nachylenia. [Noreland 2024, sekcja „Rolling resistance on gravel roads”](https://www.tandfonline.com/doi/pdf/10.1080/14942119.2024.2346881#page=9) | `UNVERIFIED`. Potrzebny jest wybieg bez momentu napędowego i hamowania na reprezentatywnej nawierzchni w obu kierunkach, z udokumentowanym nachyleniem i korektą oporu powietrza. |

Grubość warstwy, uziarnienie, wilgotność i zagęszczenie wyspy są `UNVERIFIED`. ADR 0082 pozostawia w symulacji klasę zastępczą `Grass` z nastawą `WORKING_VALUE`. Próba laboratoryjna tej klasy używa jednorodnej płyty poziomej. Krawężnik i kopiec rzeczywistej wyspy są poza pomiarem. Liczb z łoża ratunkowego LR 264 ani z drogi leśnej nie użyto do kalibracji.

## Runda 2 · próba porównawcza

Wyniki runnera dla 40 t, start 80 km/h na biegu 11, 0,50 s wybiegu, pełny hamulec, krok 0,01 s i cztery podkroki. Pary w tabeli mają kolejność polecenie skryptowe / autopilot.

| Płyta i ABS | Prędkość wejścia [km/h] | Droga [m] | MFDD [m/s²] | Maks. \|κ\| |
|---|---:|---:|---:|---:|
| Mokry asfalt, ABS wył. | 79,8066 | 81,9970 / 81,9970 | 3,0313 / 3,0313 | 1,0000 / 1,0000 |
| Mokry asfalt, ABS wł. | 79,8066 | 56,8345 / 56,8346 | 4,6592 / 4,6592 | 0,3973 / 0,3977 |
| Żwir DrivingLab, ABS wł. | 79,6370 | 51,5177 / 51,5177 | 5,1489 / 5,1489 | 0,3848 / 0,3848 |
| Zastępnik wyspy `Grass`, ABS wł. | 79,4628 | 62,6256 / 62,7959 | 4,1003 / 4,0824 | 0,3959 / 0,4056 |

Runner wykonał 39/39 prób i 164 kontrole. Wspólne 33 próby dały te same wartości CSV dla czasu wejścia, prędkości, drogi, MFDD i maksimum poślizgu co runda 1. Na zastępniku wyspy pilot wydłużył drogę o 0,1703 m i zmienił MFDD o −0,0179 m/s². Różnice względem Win64 pozostają `UNVERIFIED`.

### Odbiór lidera po fali 20

Polecenia poniżej uruchomić z projektu lidera po zakończeniu przebudowy #12. Unity Test Framework buduje i uruchamia testowy player dla `-testPlatform StandaloneWindows64`. Pliki z niego podpisuje `Application.platform = WindowsPlayer`. [Dokumentacja Unity Test Framework](https://docs.unity.cn/Packages/com.unity.test-framework%401.4/manual/reference-command-line.html)

```powershell
$out = 'C:/Users/matma/Documents/Claude/kamion/artifacts/codex-b079b-gravel-s25'
$run = Join-Path $out "player-$(Get-Date -Format yyyyMMdd-HHmmss)"
New-Item -ItemType Directory -Path $run | Out-Null
$env:KAMION_B079_PLAYER_CSV = $run
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-b079b-gravel-s25
if ($LASTEXITCODE -ne 0) { throw 'Nie udało się zająć slotu heavy' }
try {
    . ./scripts/env.ps1
    $argsB079 = @('-runTests', '-testPlatform', 'StandaloneWindows64',
        '-testFilter', 'CombinationLabTests\.B079_BrakeComparison',
        '-testResults', (Join-Path $run 'results.xml'))
    $code = Invoke-UnityBatch -BuildTarget Win64 -NoQuit -LogFile (Join-Path $run 'unity.log') -Arguments $argsB079
    if ($code -ne 0) { throw "Unity exit $code" }
    [xml]$result = Get-Content -Raw (Join-Path $run 'results.xml')
    if ([int]$result.'test-run'.passed -ne 8 -or [int]$result.'test-run'.failed -ne 0) {
        throw 'Oczekiwano ośmiu zaliczonych prób B-079'
    }
} finally {
    pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner codex-b079b-gravel-s25
    Remove-Item Env:KAMION_B079_PLAYER_CSV
}
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tests/physics/b079_grip.py $out --player-csv $run
```

Analiza czyta bazowy `$out/raw` z tej rundy. Zapisuje `win64-vs-runner.csv` (player − runner), `win64-pilot-vs-timeline.csv` (pilot − skrypt w obu środowiskach i różnica obu przyrostów) oraz osiem nakładek PNG. Jeżeli lider odświeża bazę po integracji, najpierw uruchamia ten sam skrypt z `$out` bez `--player-csv`. Wyniki CSV są diagnostyczne. Pasma terenowe dla żwiru pozostają `UNVERIFIED`.

Wizualnie wykonać pary przed/po pod slotem heavy dla High `clear` i `overcast` w DrivingLab komendą z rundy 1. W dostępnym imporcie WorldC można dodatkowo skontrolować wyspę poleceniem `pwsh scripts/visual-qa.ps1 -Scene WorldC -BuildTarget Win64 -Pc -Tier High -Lighting <pogoda> -Cameras 'biezenstwa_above,photo_biezenstwa_ground' -OutputDir <katalog>`. Obejrzeć PNG przy tej samej pozie i pogodzie. **Kafle do redo z rundy 2: brak.**

## Runda 3 · kompletność CSV

Analizator wymaga próbki bezpośrednio przed pierwszym poleceniem hamowania, kolejnych próbek w kroku 0,01 s i próbki postoju przy |v| < 0,05 m/s. Wymaga kolumn położenia, prędkości, polecenia hamowania, czasu i co najmniej jednej kolumny poślizgu. W porównaniu z runnerem sprawdza oznaczenie `WindowsPlayer` w każdym wierszu pliku playera oraz czas próbki wejściowej 0,50 s w obu plikach. Błędy podają ścieżkę, a błędy pola lub odstępu między próbkami także numer wiersza.

Regresja pokrywa cztery pary skrypt/pilot. W syntetycznej próbie wejście obu sterowań to 72 km/h, a wyniki skrypt → pilot wynoszą 40 → 49,9998 m, 5 → 4 m/s² MFDD i 0,4 → 0,6 maks. |κ|. Różnice pilot − skrypt mają odpowiednio znaki +, −, +. Usunięcie jednej próbki z pikiem poślizgu zaniżało wynik z 0,4 do 0,1. Po zmianie taki CSV jest odrzucany z podaniem miejsca luki.

```powershell
cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/physics/test_b079_grip.py
```

Pytest zaliczył 10 prób B-079 i 77 kontroli GIS. Ponowne odczytanie 39 zarchiwizowanych plików runnera z rundy 2 dało identyczne metryki i punkty wykresów. Wykresy offline i logi są w `artifacts/codex-b079c-csv-s25/`.

Pomiary testowego playera Win64 i kadry kontrolne High w pogodzie `clear` i `overcast` pozostają do odbioru po przebudowie #12 według procedury z rundy 2. Kafle do redo z rundy 3: brak.
