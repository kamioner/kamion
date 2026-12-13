# B-184 · Okna biur podczas długiej jazdy

PASS dla odbiorcy z podanym zegarem. Gałąź codex-g3-godzina-biur-s25, baza 092d75bec63f9fb220541c5949dbab42acc19908, implementacja 6a4b2f2c4, test a62745fc4. W Sky i clock-runner brak różnic bazy względem przeglądu 6da433c56.

EnvironmentLighting.cs przyjmuje SetOfficeSessionMinutes(double?) i zachowuje wartość przy Apply. Null przywraca godzinę regionalną lub preset. NightWindows.cs pamięta godzinę dla Reapply i aktualizuje tylko kanał biur przy zmianie udziału. Program.cs dodaje próbę offline. B184Wave3Tests.cs wraz z .meta sprawdza też global shadera. Postęp w STATUS.md.

## Pomiar
GameClock 1:1, kotwica 17:00, letni LP_Dusk −6°, SwitchOn 1. Przed zmianą stałe 5% z 21:00 przez cały przebieg (odtworzenie z presetu). Po podaniu minut sesji udziały według krzywej WORKING_VALUE wyniosły 40% o 17, 25% o 18, 10% o 19, 5% od 19:30 przez 20, 23:59, 00:00, 00:01 i 07:00, 22,5% o 07:30 i 40% o 08. O 18:00:30 kabina pokazuje 18:00, biura 24,875% przed i po zerowym kroku.

- PASS dotnet run --project tools/clock-runner -- <katalog-dowodów>/after. 13 próbek. Pięć stałych kadrów QA ma identyczny CSV przed i po, Knyszyn 21:00 i nominalnie 20:20 w kabinie.
- PASS PlayMode Win64 B184Wave3Tests 1/1, w tym Dusk → Night → Dusk, Reapply i powrót do QA. PHONE_RUN nieaktywny, slot heavy zwolniony w finally.
- PASS 77/77 w 104,23 s przez wgpy.cmd dla test_budget_0221, test_typology_0238, test_world_v31 i test_hero_bridge.
- Dowody w C:\Users\matma\Documents\Claude\kamion\artifacts\codex-g3-godzina-biur-s25 pod before/qa.csv, after/qa.csv, after/offices.csv, runner.log, gis.log i tests/playmode-20261212-053727.xml.

## Integracja
Brak wspólnego źródła sesji w badanej ścieżce. CabDisplaySource posiada własny GameClock. Próba wstrzykuje jego odpowiednik, zwykła jazda nadal stosuje preset. Lider powinien podłączyć wspólne minuty symulacji do kabiny i odbiorcy po starcie oraz odtworzeniu środowiska, a dla QA podać null. Cykl słońca poza zakresem. VQA High clear i overcast przed/po oraz build UNVERIFIED z powodu braku Tractor4x2_TRAKT.prefab w worktree. Odbiór PNG u lidera.
