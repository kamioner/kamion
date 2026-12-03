# Kamion #12 · arkusz pierwszego startu na Windows

Do [odbioru #12, kroki 1–2](ODBIOR-12.md). Oczekiwania wynikają z kodu. Wynik w playerze #12 pozostaje `UNVERIFIED` do wykonania prób na wydanej paczce.

## Przygotowanie profili

Rozpakuj #12 do osobnego katalogu. Użyj dwóch przeznaczonych do prób kont Windows na tym samym komputerze. Na koncie **A** uruchom Kamion po raz pierwszy. Na koncie **B/C** uruchom najpierw #11, przygotuj stan poniżej i zamknij grę normalnie. Zapisz identyfikator #11 oraz zrzuty ustawień. Istniejące konto testera zostaw do zwykłej gry. [Instrukcja, §5.1](JAK-GRAC-PC.md#51-co-wraca-po-restarcie)

Dla `woogitsugames/Kamion` pliki `settings_pc.json` i `input_bindings.json` są w `%USERPROFILE%\AppData\LocalLow\woogitsugames\Kamion`, a odrębne preferencje Unity (`PlayerPrefs`) w rejestrze bieżącego użytkownika. Kolejne ZIP-y w tym samym koncie korzystają z tych samych danych. Do powtórki próby A użyj kolejnego świeżego konta lub przywróć migawkę środowiska testowego sprzed pierwszego startu. [Identyfikacja gry](../../game/ProjectSettings/ProjectSettings.asset) · [Miejsce plików i logów](JAK-GRAC-PC.md#5-logi-dane-i-zrzuty)

## Pierwszeństwo przy starcie

| Obszar | Reguła odczytu i zachowanie na czystym profilu |
| --- | --- |
| Ustawienia PC | Pierwszy czytelny zapis w kolejności `settings_pc.json` → `.bak` → dawne klucze `diag.qualityTier`, `diag.targetFps`, `ui.hudScale` → wartości domyślne. Czytelny JSON z brakującymi polami uzupełnia model domyślny. [PcSettingsStore](../../game/Assets/_Project/Core/Settings/PcSettingsStore.cs) |
| Ekran | Dowolny `-screen-*`, `-window-mode` lub `-popupwindow` wyłącza nakładanie trybu z pliku. `Kamion-okno.cmd` podaje okno 1600 × 900. Bez tych flag obowiązuje tryb z czytelnego pliku lub `.bak`; bez obu gra pozostawia decyzję Unity. Świeży profil, zwykłe `Kamion.exe` → pełny ekran bez ramki w natywnej rozdzielczości według konfiguracji projektu. [PcSettingsRuntime](../../game/Assets/_Project/UI/Settings/PcSettingsRuntime.cs) · [DisplayModes](../../game/Assets/_Project/Core/Settings/DisplayModes.cs) · [Generator skrótów](../../scripts/postbuild-windows.py) · [Instrukcja, §1.5](JAK-GRAC-PC.md#15-pełny-ekran-i-okno) |
| Jakość | Poprawny `-tier` → jawny tier z odczytanych ustawień PC → zapisany `diag.qualityTier` → dobór z GPU, VRAM i RAM. `auto` w JSON zachowuje wcześniejszy wybór startowy, więc pozostawiony `diag.qualityTier` nadal może wygrać. Czysty profil → dobór sprzętowy do High włącznie. [GameBootstrap](../../game/Assets/_Project/Gameplay/GameBootstrap.cs) · [PcTierChoice](../../game/Assets/_Project/Rendering/Runtime/PcTierChoice.cs) · [PcTierTable](../../game/Assets/_Project/Rendering/Runtime/PcTierTable.cs) |
| Limit klatek | Poprawny dodatni `-fps` ustawia limit i wyłącza VSync w tym procesie. Bez flagi rozstrzyga odczytana para `vsync` i `fpsCap`, także przy odzyskaniu ustawień z `.bak` lub dawnych preferencji. VSync włączony → tempo monitora, limit z pliku nieaktywny. Czysty profil → VSync wyłączony, limit 60 FPS (`WORKING_VALUE` w ADR 0261). [GameBootstrap](../../game/Assets/_Project/Gameplay/GameBootstrap.cs) · [QualityTiers](../../game/Assets/_Project/Rendering/Runtime/QualityTiers.cs) · [PcSettingsData](../../game/Assets/_Project/Core/Settings/PcSettingsData.cs) |
| Sterowanie i oświetlenie | Przypisania i strojenie pada z `input_bindings.json`, pozostałe ustawienia sterowania i kierownicy z `controls.settings` i `controls.wheel`. Czysty profil → fabryczne przypisania, np. gaz `W` lub strzałka w górę i `RT` na padzie. Menu odczytuje `menu.lighting`, domyślnie „Pochmurno”. `-lighting` może zmienić oświetlenie jazdy w regionie. [InputBindingsStore](../../game/Assets/_Project/Input/InputBindingsStore.cs) · [DrivingActionCatalog](../../game/Assets/_Project/Input/DrivingActionCatalog.cs) · [StartMenuOptions](../../game/Assets/_Project/UI/StartMenuOptions.cs) · [Instrukcja, §5.1](JAK-GRAC-PC.md#51-co-wraca-po-restarcie) |
| GPS | `volumes.gpsVoice` z ustawień PC, domyślnie włączony, steruje głosem. Lokalna pinezka wraca z `nav.dest.<region>`, jeśli jest poprawna i nie zostanie zastąpiona przez trasę między kaflami. Przy aktywnym streamingu kolejność wyboru celu to `-route_to` → `nav.trip` (znane ID lub `-` oznaczające brak celu między kaflami) → cel streamera (domyślnie `tykocin`). Uruchomienie zwykłej trasy może zapisać `nav.trip` także po podaniu flagi. [PcSettingsData](../../game/Assets/_Project/Core/Settings/PcSettingsData.cs) · [NavigationService](../../game/Assets/_Project/UI/Navigation/NavigationService.cs) · [NavStreamFollower](../../game/Assets/_Project/Gameplay/NavStreamFollower.cs) |
| Naczepa | Poprawny `-trailer` → preset pomiarowy przy `-autopilot` (tryb `route` → `Gross40t`, pozostałe → `Solo`) → `lab.spawn` → `Cargo24t` (24 t ładunku). Zapisane `Solo` przy starcie w regionie bez argumentu `-trailer` daje `Empty`, czyli podpiętą pustą naczepę. Poniższe próby zakładają scenę z załadowaną naczepą i wolne miejsce startowe. [DrivingLabBootstrap](../../game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs) · [ADR 0134](../adr/0134-truck-feel.md) |

## Trzy próby

Dla **B/C** przygotuj w #11 następujący zestaw danych: tryb ekranu bez ramki, jakość Low, VSync wyłączony, limit 30 FPS, głos GPS wyłączony, podstawowy klawisz gazu zmieniony z `W` na `Num 1`, oświetlenie „Niskie słońce” i `Solo` wybrane na placu. Próbę rozpocznij bez lokalnej pinezki w Knyszynie. Dla próby offline przyjmij te wartości jako syntetyczny odczyt prawidłowych danych po #11. C wykonaj na tym samym stanie początkowym co B, bez zmian ustawień między tymi próbami.

| ID próby / wejście | Oczekiwany ekran i tempo | Oczekiwane sterowanie, GPS i zestaw |
| --- | --- | --- |
| **A · czysty profil**, `Kamion.exe` | Pełny ekran bez ramki, natywna rozdzielczość. Auto według sprzętu. Dla syntetycznego GPU dedykowanego z VRAM 8192 MB i RAM 16384 MB tabela daje **High**. VSync wyłączony, limit 60. | Gaz `W` i `RT`. Menu „Pochmurno”. Głos GPS włączony, w Knyszynie bez lokalnej pinezki. Plac i region → `Cargo24t`. |
| **B · profil po #11**, `Kamion.exe` | Bez ramki, **Low**, VSync wyłączony, limit 30. | Gaz `Num 1` i `RT`. Menu „Niskie słońce”. Głos GPS wyłączony, w Knyszynie bez lokalnej pinezki. Plac → `Solo`, region → `Empty`. |
| **C · profil po #11 z flagami**, `Kamion-okno.cmd -tier High -fps 60 -trailer 40` | Okno 1600 × 900, **High**, VSync wyłączony, limit 60. | Gaz `Num 1` i `RT`. Menu „Niskie słońce”. Głos GPS wyłączony, w Knyszynie bez lokalnej pinezki. Plac i region → `Gross40t`. Po zamknięciu i ponownym uruchomieniu `Kamion.exe` oczekuj stanu B. |

W każdej próbie otwórz menu i zrób zrzut. Sprawdź ustawienia sterowania oraz głosu, rozpocznij jazdę na Placu testowym, wróć do menu i wybierz **Knyszyn — rondo DK65/DW671, Rynek** bez streamingu. Zanotuj wskazanie zestawu w HUD lub `spawn=...` w `[LAB] DrivingLab ready`. Efektywny tier i limit potwierdź przez `[CONTROLS] menu shown` oraz `[PC_TIER]`. `[SETTINGS] pc apply startup` opisuje odczytane ustawienia, dlatego w C może wskazać Low/30. Zapisz tryb ekranu z obserwacji okna. Jeśli Knyszyn jest niedostępny w paczce, oznacz próbę regionu `UNVERIFIED`. [GameBootstrap](../../game/Assets/_Project/Gameplay/GameBootstrap.cs) · [PcSettingsRuntime](../../game/Assets/_Project/UI/Settings/PcSettingsRuntime.cs)

Zakończ próbę przed zmianą ustawień lub wyborem nowego zestawu. W C porównaj `settings_pc.json` i `input_bindings.json` przed i po (np. `Get-FileHash`) oraz sprawdź stan B na ponownym starcie. Zwykła jazda przez menu może zapamiętać region. Dane diagnostyczne zbierz przed kolejnym uruchomieniem gry. [Logi i zrzuty](JAK-GRAC-PC.md#5-logi-dane-i-zrzuty)

| Próba | ID konta testowego i migawka / build #11 | `gitSha` / `contentHash` #12 | Obserwacja menu, placu, regionu i ponownego startu | Wynik / log / PNG |
| --- | --- | --- | --- | --- |
| A | | | | `UNVERIFIED` |
| B | | | | `UNVERIFIED` |
| C | | | | `UNVERIFIED` |
