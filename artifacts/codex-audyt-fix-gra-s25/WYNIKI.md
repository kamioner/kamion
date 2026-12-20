# codex-audyt-fix-gra-s25 — 20.12.2026

Wynik offline D107 — 571/571. Źródła audytu w artifacts/codex-audyt-helium-s25 i artifacts/codex-audyt-codex-s25.

| Ustalenie | Zmiana i wynik przed → po | Test |
|---|---|---|
| W-01, TOP 5 | v1 bez CRC → v2 z CRC32 całej poprzedzającej treści w stopce (+4 B). Odczyt v1, migracja przy zapisie. Po zmianie bitu w wypłacie 100 audyt odczytał 101, teraz odzyskano 100 i odrzucono ponowną wypłatę. Dwie uszkodzone kopie blokują odczyt. | PaymentBitFlipAndMissingPrimaryRecoverWithoutSecondPayment |
| W-01 | Kontrola liczby wpisów, długości GUID i nazwy, blokada z ponowieniem. Przerwanie przed publikacją pozostawia v1. | LegacyInterruptedMigrationAndLimits |
| W-04 | Zapis ustawień pod blokadą, kontrolowany odczyt bazy, zachowanie .bak i atomowa zamiana bez kasowania pliku przy błędzie. Przy zajętej blokadzie odczyt bez przenoszenia plików. | SettingsBusyAndBackup |
| TOP 5 | Ostatni klucz wygrywał → parser odrzuca zdekodowane duplikaty na każdej głębokości, także przed nadpisaniem checkpointu. | DuplicateKeys, EmbeddedDuplicateBlocksRestoreAndOverwrite |
| W-02 | Bez limitu → maks. 64 wpisy, czyszczenie przy kolejnym chybieniu. Próba z 1000 kolejnymi colliderami. | StreamedCollidersAndRain |
| W-03 | Domyślny asfalt bez GroundSurface przy pełnym deszczu 1 → 0,625. Żwir 0,7. | StreamedCollidersAndRain, zaktualizowany RouteGroundTests do odbioru Unity |
| W-10 | Brak progu → obie prędkości i prędkość względna poniżej 0,2 m/s w ostatnim kroku. Przed pierwszym krokiem rozpięcie zablokowane. | Release, 5 przypadków |
| TOP 7 | Oferta, przyjęcie, sprzęgnięcie, kalkulacja tankowania, rampa, restart, rozładunek, restart przed kolejnym autosave, ponowienie i przyjęcie kursu powrotnego. Jedna wypłata, saldo 0 → 100. | TripRestartsAtDockAndAfterPayment |

## Dowody i odtworzenie

- loop.log — 38/38, dotnet test tools/loop-runner/Tests -c Release -p:NuGetAudit=false
- physics.log — 456/456, dotnet test tools/physics-runner/Tests -c Release -p:NuGetAudit=false. Istniejące ostrzeżenie xUnit1031 w RobustnessTests.cs.
- gis.log — 77/77, 130,97 s. Z katalogu worktree uruchomiono cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py

## Zakres i ryzyka

WORKING_VALUE — 100 000 wpisów, 32 MiB księgi, 4096 B nazwy, 1 MiB ustawień, dwa ponowienia po 2 ms, 64 wpisy cache i 0,2 m/s. Dane kursu są syntetyczne. CRC dotyczy księgi. Ustawienia zachowują edytowalny JSON. Nie przenoszono preferencji UI z PlayerPrefs. Zablokowany zapis sygnalizuje IOException. Po pierwszym przyjęciu i wypłacie kopia odzwierciedla bieżący stan, przy kolejnym przyjęciu zawiera poprzednią generację. Awaria między publikacją głównego pliku i odświeżeniem kopii może pozostawić starszą kopię mimo zapisania głównego pliku. Odzysk z wcześniejszej generacji może cofnąć ostatnie przyjęcie.

D107 — bez Unity, build_world, visual-qa i PNG. Adaptery .NET zastępują JsonUtility, PlayerPrefs i trafienie raycastu. Restart oznacza ponowne otwarcie profilu z dysku. Test sprawdza kalkulację paliwa bez symulacji zużycia i obciążenia konta. Dla kursu bez kolejnego regionu ustawiono nextRegionId na pusty tekst, ponieważ null w System.Text.Json był odrzucany przez walidator. Zachowanie Unity dla null pozostaje UNVERIFIED.

Lider — w zbiorczym odbiorze D107 uruchomić EditMode i PlayMode, zwłaszcza B941Tests, RouteGroundTests, PcSettingsTests i DeliveryLedgerTests. Sprawdzić restart na rampie w grze, przyczepność i rozpinanie na realnych obiektach.

## Zmienione pliki
- STATUS.md
- game/Assets/_Project/Core/Settings/PcSettingsStore.cs
- game/Assets/_Project/Core/Settings/UserJson.cs
- game/Assets/_Project/Gameplay/DeliveryLedger.cs
- game/Assets/_Project/Tests/EditMode/RouteGroundTests.cs
- game/Assets/_Project/Vehicle/Physics/CombinationModel.cs
- game/Assets/_Project/Vehicle/Runtime/UnityGroundQuery.cs
- tools/loop-runner/Tests/DeliveryAuditTests.cs
- tools/loop-runner/Tests/LoopTests.csproj
- tools/loop-runner/Tests/OfflineUnity.cs
- tools/physics-runner/Tests/GroundAndReleaseTests.cs
- tools/physics-runner/Tests/Tests.csproj
