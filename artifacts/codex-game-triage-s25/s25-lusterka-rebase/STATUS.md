# B-177 · Status

- Start na `fc8c85a757771d099a3506e8f98b567c0b68f4c3`, HEAD czystej gałęzi przygotowanej i uruchomionej dla B-177. Triage `1fae0ade2`. ADR 0003 i 0235 potwierdzają `pNowe = pStare + offset`.
- W tym worktree są sceny `Boot` i `DrivingLab`. W `_Generated` są Truck i Trailer, brak scen regionów Win64 potrzebnych na szew. VQA szwu `UNVERIFIED`.
- Po przygotowaniu testu regresji uruchom `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter MirrorRefreshScheduleTests` pod slotem heavy.

- Przygotowano deterministyczny ślad 144 klatek i pomiar GC. Kod bazowy dostaje jawne dt i numer klatki z LateUpdate, z zachowaniem rachunku próbki.
- Następnie uruchom `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter MirrorRefreshScheduleTests` pod heavy.

- Pierwszy import dla próby bazowej przerwany po powtarzającym się Windows error 112 i stanie 0 B wolnego na D:. Cache Unity przenoszony do katalogu tymczasowego na C:. Skorygowano kontrolną klatkę postoju przed skrętem na 79, po pełnych 32 krokach bez ruchu.
- Następnie uruchom `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter MirrorRefreshScheduleTests` pod heavy po przeniesieniu cache.

- Baza e78096767 (algorytm fc8c85a75) potwierdzona w Win64 EditMode. 8/9, regresja wykryta: 28 różnic Standing, 101 różnic maski odświeżeń w 144 klatkach. Pomiar GC przeszedł dla obu śladów.
- High DrivingLab 1920×1080, lab-cab-eye, clear i overcast: oba przebiegi zatrzymane w PlaceVehiclesForPreview (brak danych pojazdu). Brak PNG i RT. Szew wymaga importu lidera.
- Następna czynność to subskrypcja FloatingOrigin.Moved w cyklu życia lustra, potem `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter MirrorRefreshScheduleTests` pod heavy.

- Lustro subskrybuje FloatingOrigin.Moved po wyzerowaniu próbki w OnEnable i wypisuje się w OnDisable. Dodaje offset do ważnej ostatniej pozycji. Progi i budżet renderów II/IV pozostały bez zmian.
- Następnie uruchom `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter MirrorRefreshScheduleTests` pod heavy.

- Win64 EditMode po zmianie e260c625b zaliczył 9/9. W 144 klatkach 0 różnic Standing i 0 różnic maski harmonogramu. Pomiar GC.Alloc dał 0 próbek z rebase i bez rebase w pomiarze po rozgrzewce.
- Następnie uruchom `& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -m pytest -q -rs tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py` pod heavy.

- Cztery bramki GIS zaliczone przez wgpy.cmd. Wynik 77/77 bez pominięć, 98,24 s. Slot heavy zwolniony. Raport i dowody skopiowane do artifacts/s25-lusterka-rebase oraz artifacts/codex-g-lusterka-rebase-s25.
- Lider po PHONE_RUN i zajęciu heavy uruchamia `pwsh scripts/visual-qa.ps1 -Scene World_dk65-03_High -Pc -BuildTarget Win64 -Tier High -Lighting clear -Neighbours dk65-04 -TruckPose '947.169,992.747,-10.0' -Cameras 'cab-driver,cab-mirrors-left' -Width 1920 -Height 1080 -WideGlass on -OutputDir <faza-clear>`. Powtarza dla overcast oraz wykonuje próbę czynnościową z WYNIKI.md.
