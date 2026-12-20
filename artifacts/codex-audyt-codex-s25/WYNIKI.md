# Kamion · niezależny audyt 20.12.2026

**Wstrzymać włączenie KTL do zwykłej jazdy.** Dla ścieżki scen najpierw naprawić czerwone testy nawigacji i sterowania, sprawdzić brakujący szew i ochronę salda. Nie ma podstaw do odbioru całego playera na podstawie tych testów.

Baza 47c22d2da18c1621940213ddcd8f3d088df7899e, identyczna z main na starcie. Przegląd przekrojowy wybranych ścieżek. Skrócone ścieżki C# liczone od game/Assets/_Project, W oznacza World/Runtime/Streaming/WorldStreamer.cs. Logi obok raportu. Wszystkie nakłady w osobodniach to WORKING_VALUE dla jednej osoby z testem regresji. UNVERIFIED oznacza brak potwierdzenia w odpowiednim środowisku.

## Pomiary i odtworzenie

| Przebieg | Wynik | Dowód |
|---|---|---|
| wgpy.cmd -m pytest -q na tests/gis/test_budget_0221.py, test_typology_0238.py, test_world_v31.py, test_hero_bridge.py | 77/77, 138,60 s | gis.log:3 |
| dotnet test tools/physics-runner/Tests -p:NuGetAudit=false | 450/450 Debug, 4 min 8 s, ostrzeżenie xUnit1031 | physics.log:6–10 |
| dotnet test tools/NAZWA-runner/Tests -c Release -p:NuGetAudit=false | hud 17/17, loop 30/30, about 30/30, nav 185/197, controls nie skompilował się | hud.log, loop.log, about.log, nav.log, controls.log |
| dotnet run -c Release --project tools/nav-runner/Runner --no-restore | 36 zaplanowanych, 1 rozbieżność, 0 B GC w próbie planera | navcli.log:211–214 |
| pwsh -File artifacts/codex-audyt-codex-s25/ktl.ps1 | .NET 10, C# 9, produkcyjne pliki z Audit.csproj i metody W wycięte po numerach linii z bazy | Program.cs, KtlProbe.cs, ktl.log:1–8 |
| uv run --no-project python artifacts/codex-audyt-codex-s25/measure.py | drzewo Git bazy, liczone rozmiary blobów z powtórzeniami, wskaźniki LFS zamiast treści | size.log:1–13 |

Przed i po audycie brak zmian gry, danych i konfiguracji. Jedna seria pomiarów. Brak pomiaru poprawy FPS, GC w playerze, rozmiaru #12 i drogi hamowania. Bez Unity, visual QA, build_world i odczytu projektu #11. Nie otwierano raportu drugiego audytora.

## Ustalenia

1. **KRYTYCZNE dla D104 · atrapę można aktywować jako kafel.** W:1652–1667,1832–1862,1866–1877, size.log:11–12. Przy -ktl 1 brak fabryki, wynik null i wyjątek prowadzą do tego samego sześcianu z kolizją na obszarze kafla. Kod przechodzi do Activating. W śledzonych źródłach game/Assets brak przypisania fabryki. Ryzyko wjazdu na płaski zastępnik bez drogi. Domyślnie tryb wyłączony. Wymagać gotowej geometrii i kolizji, awarię kończyć MarkMissing, atrapę ograniczyć do laboratorium. Test trzech gałęzi i powrotu do sąsiada. **2–4 dni na zabezpieczenie**, osobno integracja generatora.

2. **WAŻNE · walidacja KTL nie wystarcza do publikacji.** W:1691–1715,1749–1756 i ktl.log:7–8. Sam napis KTL1 bez sidecaru przeszedł, KTL2 o tej długości odrzucono. KTL2 sprawdza katalog i CRC, brak porównania identyfikatora biblioteki ze spodziewanym w tej bramce. Wymóg docelowy docs/adr/0546-kafel-runtime.md:5–7. Niekompatybilny pakiet może trafić do fabryki. Wymagać pełnego odczytu schematu i zgodności biblioteki przed aktywacją. **2–4 dni**.

3. **WAŻNE · limit pamięci po odczycie, wyścig przy CRC.** W:1619,1694,1699–1700,1778,1797–1807. ReadAllBytes alokuje przed limitem 64 MiB. Między Exists a ReadAllText plik może zniknąć. Wyjątek po wyzerowaniu ktlRead omija MarkMissing, możliwe utknięcie Loading (UNVERIFIED). CRC wykonywane z ProgressKtlLoads na ścieżce klatki W:581. Czytać ograniczony strumień i sprawdzać CRC w zadaniu, obsłużyć błąd oraz anulowanie jednym zakończeniem. **2 dni**. Laboratoryjne 6,827 ms bez inicjalizacji wobec celu 3 ms opisano w artifacts/codex-ktl-jakosc3-s25/WYNIKI.md:3–5. To inny przebieg niż streaming.

4. **WAŻNE · nawigacja nie przechodzi CI.** tools/nav-runner/Tests/GraphQualityTests.cs:21 oczekuje 22 zakazów, navcli.log:5 pokazuje 17 oraz 5 hgv=destination. Sprawdzić te identyfikatory według tools/worldgen/navgraph/build_route_graph.py:575–581. Suma sama nie dowodzi migracji. G18 zmieniła kąt z −89,9° na −92,50779° przy tolerancji 2,5° (navcli.log:101–102). Pozostałe 10 porażek w RunnerReportTests ma kod 2, zgodny z wynikiem walidacji całego zestawu (nav.log:29–128, Runner/Program.cs:271). Nie traktować jako 12 niezależnych błędów tras. Porównać geometrię i flagi z wejściem, rozdzielić stałą próbkę raportera od bieżącego grafu, aktualizować wzorzec po odbiorze. **1–2 dni**.

5. **WAŻNE · runner sterowania nie kompiluje się.** Camera/MirrorWindowLayout.cs:96, controls.log:3, tools/controls-runner/Tests/ControlsTests.csproj:5–6. Brak typu Color blokuje również próby sterowania i odświeżania lusterek. Nie świadczy o błędzie kompilacji Unity. Uzupełnić model typu w runnerze lub wydzielić prezentację, uruchomić cały zestaw w .github/workflows/ci.yml obok nawigacji z linii 42. **0,5–1 dzień**.

6. **WAŻNE · uszkodzenie wypłaty pozostaje niewidoczne.** Gameplay/DeliveryLedger.cs:104–121,129–150, CompanyProfile.cs:18–24. ktl.log:4–5 potwierdza Paid → AlreadyPaid i saldo 100, po odwróceniu jednego bitu zapisanej kwoty odczyt 101. Blokada i zastąpienie pliku chronią zapis współbieżny, lecz nie wykrywają tej zmiany. Dodać wersję z sumą kontrolną, kopię ostatniej poprawnej generacji i migrację z próbą przerwania zapisu. **2–3 dni**.

7. **WAŻNE · kolejność duplikatów zmienia zgodę na odczyt.** Core/Settings/UserJson.cs:114, Core/SaveVersionGate.cs:13–19, Gameplay/DeliveryRecovery.cs:43–46,108–112. ktl.log:1–3 daje Allowed dla wersji 2 potem 1, Future dla kolejności odwrotnej. Ryzyko rozbieżności z JsonUtility i zapisem starszego formatu. Nadpisanie w Unity UNVERIFIED. Odrzucać powtórzony zdekodowany klucz przed deserializacją, także w checkpoint. **0,5–1 dzień**.

8. **WAŻNE · podpory pamiętają stare współrzędne.** W:1204–1218 przesuwa ciała, Vehicle/Runtime/TrailerBody.cs:149 czyta pozycję rb, Vehicle/Physics/TrailerModel.cs:291–312 trzyma kotwicę do utraty kontaktu. Przy ciągłym podparciu po rebase różnica pozycji wchodzi do sprężyny i może wymusić tarcie graniczne. Efekt w grze UNVERIFIED. Przesunąć aktywne kotwice o offset, porównać siły i momenty dwóch identycznych postojów z przesunięciem i bez. Camera/CameraRig.cs:195–213 już kompensuje pozycje i odpina zdarzenie. **1–2 dni**.

9. **WAŻNE · pozostał niezmierzony styk scen.** artifacts/lead-s25/seamfix-seam-z-po.log:3 i size.log:9. Siedem PASS, dk65-01 ↔ dk8-s8-jeroniki way 310634008 ma None / 133,892 i brak porównania kolizji. Nie potwierdzono dziury. Przycinanie w tools/worldgen/roads/build_world.py:1069–1077 oraz estymator :1687 nie rozstrzygają ciągłości kontaktu. Odtworzyć obie strony tej samej generacji, sprawdzić przekrój, normalne i przejazd w obu kierunkach z naczepą. **1–2 dni**.

10. **WAŻNE · rozmiar #11 przekracza roboczy cel.** docs/owner/BUILD-12.md:152 podaje 29 790 082 031 B, docs/PERFORMANCE_BUDGETS.md:3–9 zakłada ≤25 GB WORKING_VALUE. Różnica 4 790 082 031 B przy dziesiętnym GB. Nie utożsamiać rozmiaru ZIP z instalacją. Dla #12 zapisać skład według scen, tekstur i bibliotek, duplikaty oraz p95/p99 na trasie z rebase. **1–2 dni na pomiar**.

11. **WAŻNE · duża liczba modeli nie potwierdza grywalności.** size.log:5–7 pokazuje 1422 pliki C# w Gameplay, 1640 w EditMode i 179 w PlayMode. Przykład Gameplay/ApiaryFreight.cs:6 ma bezpośrednie odwołanie tylko w Tests/EditMode/B4213Tests.cs:3 poza definicją (rg -l ApiaryFreight game/Assets/_Project -g '*.cs'). docs/owner/BACKLOG-S109.md:3 jawnie odkłada integrację. Dalsze modele nie weryfikują dostawy. Wybrać jeden kurs z ofertą, sprzęganiem, paliwem, rozładunkiem, restartem na rampie, pojedynczą wypłatą i kolejnym kursem. Odebrać na padzie i klawiaturze w obu skórkach. **3–5 dni na próbę i spięcie istniejących elementów, UNVERIFIED**.

12. **WAŻNE · odbiór Unity pozostaje otwarty.** game/ProjectSettings/ProjectVersion.txt:1 i game/Packages/manifest.json:44 wskazują 6000.3.28f1 i URP 17.3.0. .github/workflows/ci.yml:19–21,42–44,76–84 sprawdza wybrane runnery i GIS. STATUS.md:8911 pozostawia B10205 do odbioru. Liczba plików nie mierzy pokrycia. size.log:1–3 pokazuje dwie śledzone sceny, Boot i DrivingLab. Sceny regionalne etapów 1–2 wymagają importu u lidera. Powiązać SHA, hash treści i zbiorcze XML EditMode/PlayMode z wydaniem. **1–2 dni na automatyzację**.

13. **WAŻNE przed wydaniem · otwarta weryfikacja audio.** docs/LICENSES.md:225 oznacza warunki szczegółowe SFX jako UNVERIFIED przy użytych pętlach. Brakuje zamknięcia pozycji w rejestrze. Zestawić klipy w buildzie z pochodzeniem i udokumentować potwierdzenie właściciela albo wyjąć niepotwierdzone. **0,5–1 dzień na spis**. Ocena dokumentacji projektu, bez opinii prawnej.

14. **DROBNE · limiter przekazuje NaN i nieskończoność.** Core/BusLimiter.cs:81,99–101, Gameplay/CabinBusFilter.cs:55. Próba Program.cs:15–19 dała dwie niefinitywne próbki na wyjściu (ktl.log:6). Występowanie na wejściu gry UNVERIFIED. Zamienić niepoprawne wartości na ciszę przed detektorem i buforem, test stereo. **0,5 dnia**.

15. **DROBNE · zerowy kąt maksymalny autopilota.** Input/AutopilotDriverInput.cs:21,40 i PathFollowerDriverInput.cs:18,222. Dla delta=0 oraz limitu 0 iloraz daje NaN. Domyślnie 40°. Odrzucać niepoprawną konfigurację i sprawdzić jazdę prosto. **0,5 dnia**.

16. **DROBNE · skórka bazowa jest pojedynczym punktem awarii.** UI/Skins/SkinCatalog.cs:77–90,141–167,174–184. Brak dysp lub uszkodzony obowiązkowy szablon rzuca wyjątek przy Restore, mimo izolacji błędów skórek dodatkowych. Ryzyko niedostępnego menu UNVERIFIED. D105 przewiduje wspólne tokeny i dziedziczenie (docs/adr/0546-ui-skorki.md:3–5). Wymusić sprawdzenie bazowego UXML i wiązań przed pakowaniem, przetestować brak zasobu i zmianę skórki w trakcie kursu. **1 dzień**.

17. **DROBNE · koszt historii firmy rośnie z każdym kursem.** Gameplay/DeliveryLedger.cs:76–97,129–149 czyta i zapisuje całą historię oraz wymusza Flush(true) przy obu operacjach. Łączna liczba przepisywanych rekordów rośnie kwadratowo. Zacięcie klatki UNVERIFIED. Zmierzyć długi profil i p99, dopiero według wyników rozważyć dziennik z okresową migawką. **1 dzień na benchmark**.

18. **DROBNE · kalibracja ma różny poziom pewności.** docs/04_FIZYKA.md:67,94–98 opisuje historyczne próby, próg przewrócenia z literatury UNVERIFIED i scyzoryk sprzed ADR 0228. Zielony physics.log:10 nie potwierdza zgodności z rzeczywistym pojazdem ani kontaktu na szwie. Odświeżyć wykresy hamowania, ABS, cofania 6% i przewrócenia z bieżącego SHA, porównać pusty i pełny zestaw z playerem. **2 dni**.

19. **POMYSŁ · zmniejszyć koszt obsługi fal.** scripts/cli-jobs/RULES.md:6–7 wymaga wspólnego STATUS i slotów. size.log:1–2,10 daje 51 208 plików i 1 892 077 097 B w drzewie, w tym 15 655 plików artifacts i 459 922 755 B oraz 101 backlogów numerowanych. Ryzyko konfliktów dopisków i powielania prób. Generować indeks odbioru z manifestu każdej gałęzi, zostawić ścieżkę dowodów, SHA, wynik, status Unity i komendę wznowienia. **1–2 dni**.

## TOP 10 dla lidera

1. Zablokować aktywację atrapy KTL po błędzie fabryki.
2. Domknąć walidację, limity odczytu i obsługę utraty CRC.
3. Porównać G18 i pięć krawędzi dostawczych, przywrócić zielony nav-runner.
4. Odblokować kompilację controls-runner i dodać go do CI.
5. Zabezpieczyć wypłaty i odrzucać duplikaty kluczy zapisu.
6. Sprawdzić podpory po rebase i brakujący styk dk65-01.
7. Odebrać jeden pełny kurs z restartem i pojedynczą wypłatą.
8. Uruchomić zbiorcze EditMode/PlayMode z testami D105 na tym samym SHA.
9. Zmierzyć player #12, rozmiar instalacji, zimny start i p99 streamingu.
10. Zamknąć rejestr klipów SFX przed dystrybucją.
