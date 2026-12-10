# 0195 — Autopilot „prosta 0–80–0” (straight080) dla bramek 1–2 + prosta pomiarowa 1300 m

Status: przyjęty (scalony do main 2026-11-13, `ea6fdf840`; status zaktualizowany 2026-11-16); pierwotnie: kandydat (gałąź `autopilot-0195`), nie scalone. Data: 2026-11-13. Dotyczy: ADR 0004 (rdzeń fizyki w czystym C#), 0058 (kolumna kierownicy), docs/03 bramki 1–2, docs/04 §6.3/§6.5, `docs/reports/GATE-1.md`/`GATE-2.md` (gates-s19).

## Kontekst
Bramka 1 wymaga „3 przejazdy 0–80 km/h powtarzalne ±3 %” na telefonie, bramka 2 — pakietu §6 dla pustego zestawu i 40 t, w tym hamowania awaryjnego.
Autopilot gry jeździł tylko po okręgu (`circle50/25`), więc `scripts/gate12-phone.ps1` mierzył zastępczo ruszanie 0→30/0→38 km/h na R50 (PROXY).
Pas przyspieszania placu ma 370 m; runner (.NET, te same źródła fizyki) pokazuje drogę start→postój: solo 282 m, pusty zestaw 399 m, **40 t 800 m** — zestaw nie mieści się na placu.

## Decyzja
1. **`StraightRunPilot`** (`game/Assets/_Project/Vehicle/Physics/Pilots/`, czyste C#, bez Unity, zero alokacji na krok): deterministyczny automat faz
   Settle (hamulec 1, 1 s) → Launch (gaz 1 do 80 km/h) → Hold (PI + feed-forward 0,35, 4 s w paśmie ±1,5 km/h) → Brake (pedał 1 do |v| < 0,05 m/s) → Stopped (hamulec).
   Wyjście = wyłącznie polecenia kierowcy (`DriverInput`: gaz, hamulec, wybierak D, postojowy off, kierownica); skrzynia AMT, ABS/EBS, opony — model pojazdu bez skrótów.
   Kierownica: pure pursuit do punktu na linii startu (look-ahead max(10 m, 1,2 v)), + = w prawo. Wyniki liczone online tymi samymi definicjami co runner
   (czas od pierwszego kroku z gazem; droga hamowania od położenia przed narastającym zboczem hamulca; MFDD wg R13 zał. 4 0,8 v0…0,1 v0; max opóźnienie z okna 0,1 s).
2. **Unity**: `DrivingLabBootstrap` — argument `autopilot=straight080` (+ `trailer=solo|empty|24|40`, `speed` domyślnie 80). Pilot krokowany w `FixedUpdate` (kolejność −200,
   przed `VehicleBody`), pisze `vehicle.Input` tuż przed krokiem pojazdu — niezależny od FPS. Na końcu jedna linia logcat `[AUTOPILOT] straight080 done: …` (jedyna alokacja scenariusza).
3. **Prosta pomiarowa** w generatorze placu (`DrivingLabLayout.Straight*`, `DrivingLabSceneBuilder.BuildStraight`): asfalt suchy 1300 × 14 m, z = 300 (na północ od placu, poza strefami),
   jazda na wschód od x = −620; linie krawędziowe, poprzeczki co 50 m, znaki co 100 m, kamera kontrolna `lab-straight`. 40 t staje ~ x = +180 (zapas 470 m).
4. **Runner**: kierowca `straightrun` (ten sam `StraightRunPilot`), scenariusz `tests/physics/scenarios/straight_0_80_0.json` (solo/empty/laden40, pasma jak `launch_*`/`brake_80_0_*`).
   `Metrics.FirstBrake` = pierwsze narastające zbocze pedału (pedał wciśnięty od t = 0 przy Settle nie jest początkiem hamowania; scenariusze `brake_*` zaczynają od 0 — bez zmian).
5. **Telefon**: `gate12-phone.ps1` — przebiegi `s080_solo_1..3` (70 s), `s080_empty` (80 s), `s080_40t` (120 s), walidacja linii `[AUTOPILOT] straight080 done`;
   `gate12_telemetry.py` — analiza `s080_*` z CSV (t 0–60/0–80, s 0–80, prędkość utrzymania, droga/czas hamowania, MFDD, max opóźnienie, max |poślizg| koła i czas blokady,
   odchyłka boczna w hamowaniu, błąd siodła, przegub) + powtarzalność 0–80 ×3 (±3 %, już nie PROXY). Sprawdzone na CSV z runnera: wyniki = runner.

## Budżet
Brak wpływu na render poza placem pomiarowym: +1 płyta asfaltu (12 tri), 28 pasów farby, 14 znaków — tylko scena `DrivingLab`. Fizyka: pilot = kilkadziesiąt operacji na krok, 0 B GC (test EditMode).
Draws/tris A/B na telefonie: nie mierzone (scena placu, nie świat) — lider przy APK.

## Walidacja (EDYTOR / RUNNER, nie telefon)
Runner .NET, dt 0,01 s, 4 sub-kroki (`artifacts/autopilot-0195/runner/`, wykresy PNG obejrzane):

| wariant | 0–60 | 0–80 | droga 0–80 | v przy hamowaniu | droga 80→0 | MFDD | odchyłka |
|---|---|---|---|---|---|---|---|
| solo 7,5 t | 9,93 s | 13,60 s | 157 m | 80,6 km/h | 35,69 m | 7,46 m/s² | < 1 mm |
| pusty 14,5 t | 13,14 s | 20,54 s | 270 m | 80,4 km/h | 39,49 m | 7,49 m/s² | < 1 mm |
| 40 t | 28,02 s | 47,52 s | 670 m | 79,8 km/h | 40,52 m | 7,04 m/s² | < 1 mm |

Pasma: 0–80 solo 12–32 s / pusty 20–55 s / 40 t 40–95 s (WORKING_VALUE/DERIVED jak `launch_*`); 80→0 solo 32–55 m, zestaw 35–61,2 m (R13 typ 0 N3, SOURCED); MFDD 5–8 m/s² — wszystko w tolerancji.
Powtarzalność runnera 0–80 ×3 (kursy 0/37/113°): 0,00 %; dt 1/50…1/120: ≤ 5 %. Testy .NET 274/274 (w tym nowe `StraightRunTests`).

Unity — **EDYTOR, nie telefon** (Unity 6000.3.28f1 batchmode, scena DrivingLab po regeneracji, PhysX + model gry, timeScale 8, fixedDt 0,01 s;
PlayMode `StraightRunAutopilotTests` 3/3 + `DrivingLabSceneTests` 5/5, EditMode `StraightRunPilotTests` 4/4; CSV + PNG `artifacts/autopilot-0195/playmode/`):

| wariant | 0–60 | 0–80 | droga 0–80 | v przy hamowaniu | droga 80→0 | MFDD | max opóźn. | odchyłka | Δ 0–80 / Δ drogi vs runner |
|---|---|---|---|---|---|---|---|---|---|
| solo ×3 | 10,01 s | 13,67 / 13,67 / 13,67 s | 157 m | 80,6 km/h | 35,62 m | 7,45 m/s² | 7,98 m/s² | < 1 mm | +0,5 % / −0,2 % |
| pusty 14,5 t | 13,24 s | 20,68 s | 272 m | 80,4 km/h | 39,45 m | 7,47 m/s² | 7,69 m/s² | < 1 mm | +0,7 % / −0,1 % |
| 40 t | 28,25 s | 47,80 s | 673 m | 79,8 km/h | 40,78 m | 6,91 m/s² | 7,31 m/s² | 4 mm | +0,6 % / +0,6 % |

Powtarzalność 0–80 ×3 w edytorze: 0,00 % (granica bramki 1: ±3 %). Ten sam CSV z Unity przez `gate12_telemetry.py`: wszystkie kontrole PASS
(max |poślizg| koła w hamowaniu 0,23 solo / 0,17 pusty / 0,21 40 t, czas blokady 0 s, max |dv|/krok 0,08 m/s, błąd siodła ≤ 0,17 mm). 40 t staje na x = 183 m (prosta do 650 m).
Wykresy obejrzane: zmiany biegów 4→12 jak w runnerze, AMT redukuje 12→10 przy utrzymaniu 40 t (gaz PI ~0,37), ABS cykluje poślizg −0,05…−0,15 bez blokady,
nurkowanie kabiny ~3° przy hamowaniu, odbicie przy zatrzymaniu. `tools/telemetry/plot.py`: kolumny tylko-runnera (np. `trailer_a_lat`) jako puste serie, żeby CSV z Unity/telefonu się rysowały.

Od B-572 wspólny eksport sprawdza wszystkie ścieżki PNG przed zapisem. Przy kolizji CLI podaje oba źródła i ścieżkę wyjściową, zwraca kod 2 i zachowuje dotychczasowe pliki.

Od B-879 wykres fizyki wymaga ścisłego wzrostu znaczników `t` w kolejności CSV. Przy powtórzeniu lub cofnięciu czasu CLI zwraca kod 2 i podaje ścieżkę CSV, pole `t`, fizyczne linie obu próbek oraz ich wartości. Walidacja odbywa się przed rysowaniem i zachowuje istniejący PNG dla tego wejścia.

Od B-636 analizator straight080 wymaga kompletnej, skończonej i ściśle rosnącej osi `t`. Błędny ślad dostaje FAIL z polem, numerem wiersza danych (od 1, bez nagłówka) lub lokalizacją względem nagłówka i ścieżką CSV. Pozostałe przebiegi są nadal analizowane.
Czas blokady to suma `t[i] − t[i−1]` dla próbek okna hamowania z prędkością powyżej 1 m/s, w których co najmniej jedno koło ma poślizg poniżej −0,5. Próbka opisuje odstęp kończący się w jej znaczniku czasu, więc pierwsza próbka hamowania może wykorzystać znacznik poprzedzający to okno. Jednoczesna blokada kilku kół liczy dany odstęp raz. Kontrola kompletności B-558 nadal obowiązuje.

Od B-672 analizator bramek 1–2 sprawdza unikalność nazw nagłówków CSV przed mapowaniem kolumn. Powtórzenie nazwy, także przy identycznych wartościach, oznacza dany przejazd jako FAIL i wyklucza go z powtarzalności. JSON i Markdown wskazują ścieżkę CSV, pole oraz pozycje kolumn (od 1). CLI nadal publikuje raport dla całej serii i zwraca 0 po jego zapisaniu.

Od B-732 w obrębie jednej serii danego urządzenia powtarzalność liczy każdy zestaw zdekodowanych rekordów CSV najwyżej raz. Obowiązuje kolejność numerów prób. Zmiana nazwy pliku, cytowania pól lub końców wierszy CSV nie tworzy nowego śladu. Raporty JSON i Markdown wskazują wykluczoną próbę, jej CSV oraz pierwszą zaliczoną próbę z tymi rekordami i jej CSV. Kontrole fizyki są publikowane dla wszystkich prób. Reguła dotyczy osobno serii `s080_solo_` i `c50_solo_`.

Od B-771 obecność kilku plików `drive-*.csv` w katalogu `telemetry` przebiegu lub jego podkatalogach daje FAIL (`ambiguous_telemetry`). JSON podaje listę `telemetry_candidates`, a Markdown pokazuje wszystkie ścieżki. Analizator pomija ten przebieg przy obliczaniu powtarzalności i kontynuuje analizę pozostałych. CLI zwraca 0 po zapisaniu raportów.

Od B-787 analizator porównuje liczbę pól każdej próbki z nagłówkiem przed analizą fizyki i obliczeniem skrótu śladu. Pierwsza niezgodność oznacza FAIL (`csv_width`) danego przebiegu. JSON i Markdown podają ścieżkę CSV, numer próbki od 1 bez nagłówka oraz oczekiwaną i odczytaną liczbę pól. Reguła obejmuje prostą, łuk i postój. CLI nadal publikuje raport dla całej serii i zwraca 0 po jego zapisaniu.

Od B-823 łuki C50 i C25 korzystają ze wspólnej walidacji osi `t` przed wyborem okna jazdy i pomiarem czasów. Ślad musi mieć co najmniej jedną próbkę, a znaczniki muszą być skończone i ściśle rosnące. JSON i Markdown wskazują próbę, plik CSV, pole, pozycję i przyczynę błędu. Błędna próba C50 solo wypada z obu metryk powtarzalności PROXY. CLI publikuje wyniki pozostałych prób i zwraca 0 po zapisaniu raportów.

Od B-834 skrót śladu powtarzalności porównuje wartości liczbowe próbek, w tym znaczniki `t`. Zapisy `10`, `10.0` i `1e1` są równoważne. Pola `config_id` i `commit` zachowują dokładną treść. Komórki liczbowe, których parser nie może odczytać, zachowują zapis źródłowy w skrócie.

Od B-876 analizator odczytuje CSV w trybie `strict=True`. Błąd składni odczytu oznacza FAIL (`csv_syntax`) danego przejazdu. JSON i Markdown wskazują ścieżkę, fizyczną linię pliku od 1 oraz komunikat czytnika. Pozostałe przebiegi nadal wchodzą do analizy, a CLI zwraca 0 po zapisaniu raportów.

Od B-891 analizator porównuje pełne etykiety `BuildInfo.ShortLabel` z `gameSummary.build` w `metrics.json` i ze wszystkich próbek kolumny `commit`. Robi to osobno dla prób 1–3 każdej serii straight080 i C50 PROXY na danym urządzeniu. Różne znane etykiety wewnątrz przejazdu lub między przejazdami dają `INCOMPLETE` dla obu czasów. JSON i Markdown zachowują czasy poszczególnych prób i wskazują etykiety, źródła oraz zakres konfliktu. Gdy brakuje znanej etykiety choć jednej próby, zgodność oznaczeń ma status `UNVERIFIED`, o ile dostępne dane są zgodne. Fizykę i powtarzalność czasów dla takich archiwów ocenia się według dotychczasowych reguł. CLI zwraca 0 po zapisaniu raportów. Weryfikacja dotyczy etykiet z telemetrii. Skrót zawartości Win64 można sprawdzić w `build-id.json` według ADR 0276.

Od B-914 dopasowanie promienia łuku wymaga obu kolumn pozycji (`x` i `z`) oraz skończonych wartości w oknie ustalonym. Wadliwy przejazd dostaje FAIL (`position_coverage`). JSON i Markdown podają plik CSV, pole, źródłową wartość i pozycję pierwszej wadliwej próbki dla każdej osi lub brak kolumny w nagłówku. Wadliwa próba C50 solo wypada z obu miar powtarzalności. Po zapisaniu obu raportów CLI zwraca 0.

## Otwarte
- **Pomiar na telefonie** (lider): APK z tej gałęzi + `pwsh scripts/gate12-phone.ps1 -Apk <apk> -UseExistingLock -Only s080_solo_1,s080_solo_2,s080_solo_3,s080_empty,s080_40t`,
  potem `uv run --project tools/perf python scripts/gate12_telemetry.py <OutDir>`; liczby z telefonu do GATE-1/GATE-2 (zastąpić PROXY).
- Scena `DrivingLab.unity` regenerowana w tej gałęzi (`build-lab.ps1 -SkipAudio`) — wspólna scena: decyzja lidera przy scalaniu (alternatywa: regeneracja po scaleniu).
- Hamowanie na mokrym / bez ABS jako wariant autopilota (`speed`, nawierzchnia) — poza zakresem; runner ma `brake_80_0_wet*`.

## Uzupełnienie s25 · B-068

- Generator aktualizuje siatki pod istniejącym GUID-em i zachowuje fileID według nazwy siatki. Dawne subassety pozostają dostępne dla zapisanych referencji.
- Scena i oba prefaby graybox dopasowują fileID po ścieżce hierarchii i typie komponentu. Dla obiektów instancji prefabów kluczem jest instancja i referencja do obiektu źródłowego. Zapis przelicza lokalne odwołania w tekstowym YAML Unity i zachowuje odwołania z GUID-em.
- Dwie generacje Win64 z tymi samymi wejściami zmieniły 0 z 80 plików po poprawce. Dowody i komendy odbioru są w `artifacts/codex-b068-drivinglab-s25/WYNIKI.md`.
