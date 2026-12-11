# B-162 · Potwierdzanie trybu ekranu

Rozmiar M (WORKING_VALUE). Odbiór obejmuje EditMode, smoke Win64. Baza triage’u `1fae0ade2`. Zacznij od SHA wskazanego przez lidera po zwolnieniu zamrożenia #12 i odtwórz problem.

## Cel

Po przerwaniu działania gry w oknie potwierdzenia następny start odtwarza ostatni zatwierdzony tryb wyświetlania.

`PcSettingsPanel.Apply` zapisuje `Pending` przez `Commit` przed `OpenConfirm`; `KeepDisplay` zamyka okno. ADR 0270 opisuje potwierdzenie.

## Zamknięta lista zapisu

- `game/Assets/_Project/UI/Settings/PcSettingsPanel.cs`
- `game/Assets/_Project/UI/Settings/PcSettingsRuntime.cs`
- `game/Assets/_Project/Tests/EditMode/PcSettingsTests.cs`
- `artifacts/codex-game-triage-s25/s25-tryb-ekranu/STATUS.md`, `artifacts/codex-game-triage-s25/s25-tryb-ekranu/WYNIKI.md` oraz logi i PNG w tym samym katalogu. Kopia dowodów do `C:/Users/matma/Documents/Claude/kamion/artifacts/s25-tryb-ekranu/`.

Zakaz edycji i commitowania plików spoza tej listy. Pracuj wyłącznie na swojej gałęzi we własnym worktree, bez pushowania i scalania. Zachowaj `.meta`, ProjectSettings, Packages, asmdef, wspólne sceny i prefaby. Wyjściami prób są dane tymczasowe albo dowody w powyższym katalogu. Obowiązuje zakaz zapisu do `Data/raw/derived` i `Data/Regions/*/generated`. Korzystaj z zaimportowanych danych. Gdy generator wymaga przebudowy i importu, przekaż delta i listę kafli liderowi do osobnego przebiegu po #12. Używaj OSM/GUGiK i licencjonowanych referencji, bez Google Maps/Street View/Earth i cudzych marek. Ewentualne ręczne poprawki danych to jawne `authored_overrides` w obrębie listy. Braki oznacz `UNVERIFIED`.

## Wykonanie i kryterium odbioru

1. Odtwórz błąd w próbie bazowej i zapisz wejścia, wynik oraz SHA. Jeśli nowszy kod już spełnia kryterium, podaj dowód.
2. Rozdziel podgląd od trwałego zapisu trybu. Zachowaj zaakceptowane ustawienia niezwiązane z ekranem. Doprowadź `KeepDisplay`, timeout, cofnięcie i zamknięcie panelu do jednoznacznego stanu, z uwzględnieniem rzeczywistego trybu okna i opcji CLI.
3. EditMode `PcSettingsTests` na katalogu tymczasowym: ponowny odczyt przed decyzją, po akceptacji i po timeout/revert. Porównaj stan pliku, aktywny tryb i inną zmienioną opcję. W Win64 powtórz przerwanie na kopii profilu, bez modyfikacji profilu użytkownika.
4. Sprawdź okno potwierdzenia w Boot i w pauzie jazdy, zrzuty playera przed/po. Wykonaj High clear/overcast na tle DrivingLab dla kontroli obrazu.

## Uruchomienie i raport

Unity wymagane do wskazanych testów i odbioru. Testy uruchom poleceniem `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter <klasa>` (lub `-Platform PlayMode` dla klas PlayMode) albo `& $wg -m pytest -q <pliki-testow-z-listy>` dla Pythona. We wszystkich zadaniach cztery bramki budżetowe muszą być zielone.

```powershell
$wg = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
& $wg -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```

Przed Unity lub `build_world` sprawdź `C:/Users/matma/Documents/Claude/kamion/artifacts/locks/PHONE_RUN` (gdy blokada istnieje, sprawdzaj co 60 s). Zajmij slot `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-tryb-ekranu`. Zwalniaj w `finally` przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner s25-tryb-ekranu`. Jeden proces Unity na projekt. Długie komendy uruchamiaj na pierwszym planie. Generator i pytest wywołuj przez `wgpy.cmd`. Jeżeli Unity zapisze niezamówiony plik ustawień, przywróć wersję bazową przed commitem.

Visual QA przed i po przez `pwsh scripts/visual-qa.ps1 -Scene <scena> -Pc -BuildTarget Win64 -Tier High -Lighting <clear|overcast> -OutputDir <katalog-fazy-i-pogody>`. Dobierz ten sam kadr, FOV i rozdzielczość. Otwórz PNG i zapisz obserwację. Pole manewru, UI i dźwięk oceniaj dodatkowo w podanej próbie czynnościowej, z logiem lub zrzutem playera. Przy braku właściwego importu lider wykonuje porównanie na identycznych konfiguracjach przed/po. Zapisz status integracji jako `UNVERIFIED` do czasu wykonania próby.

Po każdym kroku commit WIP i wpis do indywidualnego `STATUS.md` z następną komendą. W raporcie podaj wynik, pliki, liczby przed/po, dowody, czynności pozostające do odbioru i następny krok dla lidera.
