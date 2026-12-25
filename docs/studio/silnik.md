# silnik: czy działa płynnie i stabilnie?

Stan 25.12.2026, gałąź `studio-silnik`. Źródła: kod, logi i pomiary z `artifacts/`, zrzuty `menu.jpg` i `hud.jpg`. Nic nie było uruchomione w Unity; miejsca do sprawdzenia mają znak UNVERIFIED.

## Co było od kliknięcia do pierwszego ruchu
1. Klik w menu wywoływał `SceneManager.LoadScene`, czyli wczytanie w jednej klatce. Menu zamarzało bez żadnej informacji.
2. W tej samej klatce szedł cały start sceny: kolizje (441 siatek, 60 ms), pojazd, kabina, ekran jazdy, nawigacja, szukanie miejsca, kafle.
3. Potem pierwszy obraz. Log `codex-odbior-13-s25/picTclear` (GTX 1070, High): pierwsza klatka 2076 ms. Starsze pomiary `artifacts/pc/DOM`: dwie zamrożone klatki z rzędu, zwykle ok. 780 i 100–220 ms, raz 2337 i 2333 ms.
4. Gracz dostawał sterowanie od razu, a zapisany kurs dopiero później: gra czekała na kafle do 30 s i **przenosiła ciężarówkę na jego oczach**.
5. Sąsiednie kafle doczytywały się już w czasie pierwszych metrów.

Te same dane były czytane kilka razy w jednej klatce: graf dróg 2 razy, mapa nawigacji 2 razy, lista kafli (640 KB) do 3 razy, do tego łączniki tras (1,7 MB). Ile to trwa, pokażą znaczniki.

## Gdzie gra dalej czeka
- **Budowa sceny** nadal zajmuje jedną długą klatkę. Teraz jest za ekranem ładowania, ale pasek wtedy stoi. Unity nie dzieli tej pracy; trzeba by zapisać scenę startową tak jak kafle (pomysł 2).
- Włączenie sceny kafla w czasie jazdy, ok. 90 ms.
- Powrót do menu jest wczytaniem w jednej klatce.

## Co grozi zapisowi
- Po błędzie wznowienia (`m_ResumeError`) gra **przestaje zapisywać kurs do końca sesji** (chyba że gracz go porzuci), a widać to tylko na karcie zlecenia. Najpoważniejsze.
- Gdy brakuje głównego pliku kursu, a jest `.bak`, gra odmawia odczytu i zapisu zamiast odtworzyć kopię (`DeliveryRecovery`).
- Zapis na dysk idzie w głównym wątku z pełnym opróżnieniem bufora: możliwe przycięcie co 30 s na wolnym dysku. UNVERIFIED.
- Dobrze: zapis przez plik tymczasowy, suma kontrolna, blokada, brak zapisu w trakcie wznawiania. `codex-integ-gra-s25` poprawia kopię księgi, więc tych plików nie ruszałem.

## 10 pomysłów (1–5; radość, praca, ryzyko)
| # | Pomysł | Radość | Praca | Ryzyko |
|---|---|---|---|---|
| 1 | **Ekran ładowania z prawdziwym postępem, start rozłożony na klatki** (zrobione) | 5 | 3 | 3 |
| 2 | **Scena startowa budowana porcjami jak kafle** | 4 | 4 | 4 |
| 3 | **Zapis: odtworzenie z kopii, widoczny błąd, ponowienie** | 5 | 2 | 3 |
| 4 | Dysk: wspólne tekstury i siatki między kaflami (build szacowany na 23 GB) | 3 | 5 | 4 |
| 5 | Rozbicie włączania kafla poniżej 40 ms | 4 | 4 | 4 |
| 6 | Rozgrzanie shaderów dla Direct3D 11 (dziś zbiory są tylko dla Vulkan: „0 of 2 collections”) | 4 | 2 | 2 |
| 7 | Zapis kursu poza głównym wątkiem | 2 | 2 | 4 |
| 8 | Automatyczna próba dwóch kursów z ponownym uruchomieniem | 3 | 3 | 1 |
| 9 | Ładowanie zaznaczonego miejsca już w menu | 3 | 2 | 3 |
| 10 | Samoczynne obniżenie jakości, gdy karta nie nadąża | 3 | 3 | 3 |

## Trzy wybrane i licznik każdego
1. **Spokojny start** (zrobione, niżej). Licznik: `[STARTUP] ready total=` oraz `after-reveal worst=`. Cel roboczy: po odsłonięciu 0 klatek ponad 100 ms.
2. **Scena startowa porcjami.** Licznik: `worst=` w wierszu `[STARTUP] stage=build`. Cel roboczy: poniżej 300 ms.
3. **Zapis, który sam się naprawia.** Licznik: na 20 prób zabicia procesu w trakcie kursu 20 poprawnych wznowień i zero podwójnych wypłat. Dopiero po wejściu `codex-integ-gra-s25`.

## Zbudowane: szybki i spokojny start
- Po wyborze miejsca od razu ekran ładowania: nazwa miejsca, pasek, procent i co się teraz dzieje. Kolory z wybranej skórki. Bez animacji udającej pracę.
- Postęp pochodzi z wykonanej pracy i nigdy się nie cofa. Udział kroków w pasku jest roboczy (WORKING_VALUE); ustawić go z logów.
- Scena wczytuje się w tle, dane map są rozbierane raz, poza głównym wątkiem.
- Start jazdy podzielony na trzy części w osobnych klatkach.
- Obraz, dźwięk i sterowanie pojawiają się, gdy stoi ciężarówka, jest grunt pod nią, zapisany kurs jest na miejscu, bliskie kafle są gotowe, a 10 klatek z rzędu trwa najwyżej 50 ms. Kafle mają limit 15 s, kurs 35 s, obraz 5 s; po limicie gra rusza bez czekania.
- Błąd lub brak postępu: zdanie dla gracza i powrót do menu.
- Przejazdy mierzone (`-autopilot`, `-telemetry 1`) startują w całości od razu i nie czekają na kafle ani kurs. Przy `-autopilot` ciężarówka rusza, zanim zniknie ekran.
- `-loader 0` włącza stary start, do porównania w tym samym buildzie.

Pliki: `Core/StartupQueue.cs` (czysta kolejka), `Core/StartupPrepared.cs`, `Core/StartupGate.cs`, `Gameplay/GameLoader.cs`, `UI/LoadingScreen.cs`. Decyzja: `docs/adr/DRAFT-silnik-ekran-ladowania.md`.

**Zmiana w pomiarach:** `loads.seconds` w `run.json` liczy teraz czas od kliknięcia do odsłonięcia gry, więc nie porównywać ze starymi liczbami bez `-loader 0`. Okno pomiaru klatek zaczyna się po odsłonięciu.

## Co zmierzyć w grze
Ten sam build, zimny i ciepły start, `knyszyn-w` i `dw669-wiadukt`, raz normalnie i raz z `-loader 0`:

| Co | Gdzie |
|---|---|
| Czas od kliknięcia do jazdy | `[STARTUP] ready total=` |
| Najdłuższa ukryta klatka i jej krok | `worst-hidden=`, `[STARTUP] stage=… worst=` |
| Z czego składa się start jazdy | `[STARTUP] mark=… ms=` |
| Pierwsze 5 s jazdy | `[STARTUP] after-reveal … over50= over100=` |
| Kroki pominięte po limicie | `result=skipped` |

Obejrzeć:
1. Czy ekran ładowania zasłania wszystko, także kartę zlecenia i lusterka, i czy nie miga przy zmianie sceny.
2. Zapisany kurs w innym kaflu: po odsłonięciu ciężarówka stoi już na miejscu.
3. Esc, Enter i strzałki w czasie ładowania nic nie robią; po odsłonięciu działają.
4. Dźwięk silnika zaczyna się razem z obrazem.
5. Nieistniejące miejsce (`-scene World_brak`): menu ze zdaniem wyjaśnienia.
6. Obie skórki, 1280×720 i ekran ultraszeroki.

## Sprawdzone i niesprawdzone
- Sprawdzone: testy kolejki 14/14, `spawn-runner` 65/65, `loop-runner` 75/75, `settings-runner` 3/3. `nav-runner` 263/264; nie przechodzi test nagrań głosu, bo pliki WAV są tu tylko wskaźnikami LFS. Cały kod gry i testów kompiluje się kompilatorem Unity z jego bibliotekami, bez uruchamiania Unity.
- UNVERIFIED: wszystko, co widać i słychać, zysk czasu, testy PlayMode (dwa dotyczą tej zmiany: `BootScene_ShowsMenu…`, `FailedLoad_ReturnsToMenuWithNotice`), powrót do menu po błędzie w połowie wczytywania, build na Androida.
- Ograniczenie: dysku, który przestał odpowiadać, gra nie przerwie. Powrót do menu czeka wtedy na Unity.

## Uwagi Astry
Astra nie odczytała kodu, oceniała same obrazy.

| Uwaga | Decyzja |
|---|---|
| Brak „Kontynuuj” w menu | Przyjęta, dla działu `interfejs`. Na `menu.jpg` przycisku nie ma; zapis wznawia się sam po starcie. |
| Ucięty wiersz zlecenia, mapa bez relacji, mała prędkość | Poza działem: `interfejs`, `kariera`. |
| „Zapisano” po udanym zapisie | Przyjęta do wybranego 3. Napis „Zapisano kurs” jest tylko w panelu zapisu; zapis samoczynny i wypłata niczego nie pokazują. |
| Próba drogowa wydajności | Przyjęta jako pomysł 8. Pomiar klatek i autopilot już są, brakuje pełnego kursu z cofaniem i wypłatą. |
| Pamięć drogi powrotnej | Odrzucona na teraz: kafel zostaje w pamięci jeszcze 300 m za progiem wczytania. Wrócić, jeśli log pokaże ponowne wczytania. |
| Punkt odtworzenia przed bramą | Odrzucona: zapis jest już przy każdej zmianie etapu i co 30 s. |
| Wersja i hash poza menu | Przyjęta, dla działu `interfejs`. |
| Test dwóch kursów z ponownym uruchomieniem najpierw | Częściowo: potrzebny (pomysł 8), ale zadanie wskazało najpierw start. |
| Progi p99 < 25 ms i zero klatek > 100 ms | Zero ponad 100 ms przyjęte jako cel roboczy. O p99 decydują budżety w `docs/PERFORMANCE_BUDGETS.md`. |

## Fala 5 · Zapis kursu i wypłaty · 26.12.2026

Gałąź `studio-f-silnik` zawiera poprawki z `codex-integ-gra-s25`. Poniższe zmiany zastępują diagnozę zapisu z 25 grudnia.

- Już pierwszy zapis kursu firmy ma własną kopię. Przy braku lub uszkodzeniu pliku gra sprawdza sumę kontrolną kopii, firmę, zlecenie i ostatni wpis księgi. Odtwarza plik pod blokadą. Nie zastępuje nowszej wersji ani nie wznawia wcześniejszego kursu w miejsce aktualnego.
- Gdy menu nie odczyta firmy, można wybrać „Ponów odczyt”. W trasie błąd zatrzymuje jazdę i daje wybór między ponowieniem a powrotem do menu. Przy błędzie okresowego zapisu można też jechać dalej. Wtedy zostaje napis „Kurs niezapisany”, a gra ponawia próbę co 10 sekund. Po powodzeniu przywraca zwykły rytm zapisu. Napis „Zapisano” trwa 2 sekundy. Oba czasy są robocze (WORKING_VALUE).
- Przy wyjściu do menu i zamknięciu gry w Windows nieudany zapis wymaga decyzji gracza. Gra nie zapisuje pozycji startowej zamiast niewznowionego kursu. Jeśli obie kopie są uszkodzone, ponowienie wymaga przywrócenia czytelnych danych.
- Przy rampie najpierw powstaje punkt powrotu. Księga rozstrzyga, czy nastąpiła wypłata. Ponowienie używa tego samego identyfikatora i nie zmienia kwoty. Ekran wypłaty potwierdza wpis po odczytaniu kwoty z księgi. Wczytana wcześniejsza wypłata ma opis „Wypłata w historii”.
- Kurs i księga zachowują dotychczasowe formaty. Dla każdego pliku gra opróżnia bufory dwóch plików roboczych przed podmianą głównego. Gdy po przerwaniu zostały `.tmp` i `.mirror`, obowiązuje poprzedni stan. Sam `.mirror` po podmianie głównego czeka na przeniesienie do `.bak`. Nie usuwać tych plików ręcznie przy odzyskiwaniu.

### Wyniki poza Unity

- Kompilator C# z bibliotekami Unity 6000.3.28f1 przyjął Game.UI, Game.Gameplay, Game.Tests.EditMode i Game.Tests.PlayMode. Dodatkowo sprawdzono kod zamykania gry dla Windows bez symbolu UNITY_EDITOR.
- `dotnet test` w Release — loop-runner 128/128, hud-runner 61/61. Testy obejmują uszkodzenie, brak pliku, blokadę kopii, symulowany błąd pełnego dysku, pierwsze przyjęcie po wypłacie, stare zapisy i ponowienia. W pomiarze logiki oczekiwania na ponowienie 0 B alokacji. Sam zapis nadal wykonuje operacje dyskowe synchronicznie.
- Oddzielna próba .NET — 24/24 poprawne wznowienia, po jednej wypłacie. Proces testowy kończył się bez sprzątania w sześciu miejscach zapisu kursu lub wypłaty. W 12 próbach dodatkowo usunięto testowy plik główny. Wyniki w `artifacts/studio/fala5/silnik/probe.log`. Próba używa zastępczej obsługi JSON z loop-runner.
- nav-runner 278/279. Test nagrań GPS wymaga prawdziwego WAV, tutaj GPS_B01_01.wav jest wskaźnikiem LFS.

### Do obejrzenia w grze · UNVERIFIED

Na osobnej firmie testowej, z kopią całego katalogu, sprawdzić w obu skórkach przy 1280×720 i na szerokim ekranie.

1. Przyjąć kurs, przejechać granicę kafli, zamknąć grę. Przy wyłączonej grze odłożyć główny plik kursu poza profil. Po „Kontynuuj” sprawdzić pozycje obu pojazdów, ładunek i stawkę. Powtórzyć z uszkodzoną treścią.
2. Przy niedostępnym zapisie firmy wybrać „Ponów odczyt” po przywróceniu dostępu. Przy błędzie wznowienia w scenie sprawdzić ponowienie i powrót do menu bez zmiany zapisanej pozycji.
3. Zablokować zapis w czasie jazdy. Sprawdzić pauzę, dźwięk, mysz, Enter, pad, dalszą jazdę i brak „Zapisano”. Przywrócić dostęp, sprawdzić automatyczne ponowienie i kolejny zapis po 30 sekundach. Osobno sprawdzić Esc i Alt+F4 przy błędzie.
4. Przerwać grę przy potwierdzaniu rozładunku. Po powrocie ma być zestaw przy rampie do rozliczenia albo jedna wypłata w historii. Sprawdzić saldo, koszt paliwa i przyjęcie następnego kursu.
5. W profilerze sprawdzić alokacje w jeździe, czas zapisu na wolnym dysku i czy komunikat nie zasłania wskazówek. Pełny fizyczny dysk, utrata zasilania i działanie w gotowej grze pozostają UNVERIFIED.
