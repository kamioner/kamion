# Odbiór wersji testowej nr 12 na PC

Szkic do uzupełnienia po zbudowaniu paczki. Lider wpisuje wariant buildu (68 kafli etapu 1 albo 81 kafli etapów 1 i 2), identyfikator paczki oraz dostępne starty i trasy dla testerów.

Przy każdym kroku zapisz `OK` albo `BŁĄD`. Przy błędzie opisz miejsce, kierunek jazdy, objaw i kroki odtworzenia. Uruchom `Zbierz-logi.cmd` przed kolejnym startem gry. Zapisz zrzut lub nagranie, jeśli możesz. Klawisze podano dla domyślnych przypisań. [Jak zebrać logi i zrzuty](JAK-GRAC-PC.md#5-logi-dane-i-zrzuty)

1. **Rozpakowanie i start.** Rozpakuj paczkę do osobnego katalogu i uruchom `Kamion-okno.cmd`. Zapisz konfigurację PC, wersję sterownika oraz `gitSha` i `contentHash` z `build-id.json`. W **Informacje → OpenStreetMap** sprawdź dopisek o bazie nawigacji **ODbL 1.0**. Otwórz `kamion-nav-odbl.zip` znajdujący się obok `Kamion.exe`.
2. **Menu i dostępne starty.** Sprawdź Plac testowy i wykonaj [ścieżki z tabeli Boot](#próba-offline--wybór-startu-w-boot) osobno klawiaturą i padem. Zapisz liczbę kroków, nazwę startu i miejsce, w którym pojawił się zestaw. Dla Paderewskiego sprawdź stronę jezdni, kierunek i kolizję przy starcie.
   Pierwszy start i zachowanie ustawień po #11 sprawdź na kontach testowych według [arkusza profili Windows](ODBIOR-12-PROFILE.md).
   - **Pierwsza jazda na placu (B-218).** Wykonaj [sześć kroków samouczka](JAK-GRAC-PC.md#pierwsza-jazda-na-placu) na domyślnych przypisaniach, najpierw klawiaturą, potem padem. Przed drugą próbą wróć do menu i ponownie wejdź na plac z tym samym wariantem sprzęgniętego zestawu. Zapisz `OK` albo `BŁĄD` osobno dla każdego kroku i urządzenia. Cała próba jest zaliczona, gdy wszystkie 12 obserwacji ma `OK`.
3. **Przejazdy z naczepą.** Jedź w obu kierunkach na odcinkach z tabeli. Na każdym styku zwróć uwagę na uskoki, skoki naczepy, zapory, chwilowy zanik drogi, opóźnione doczytanie i zacięcie obrazu. Jeśli droga jest zamknięta zgodnie z mapą odbioru, sprawdź oznakowanie i objazd.
4. **Nawigacja ciężarowa.** Wyznacz cel za stykiem kafli, przekrocz styk i sprawdź, czy prowadzenie i głos działają dalej. Zjedź raz z trasy i sprawdź przeliczenie. Przejedź wskazane przez lidera manewry objęte zakazem lub nakazem OSM, również z odcinkiem pośrednim. Sprawdź prowadzenie przez dostępny objazd, ograniczenia HGV i właściwą łącznicę. Przy błędzie zapisz początek, cel, trasę wybraną przez GPS i oznakowanie w miejscu manewru.
5. **Powtórka odbioru #11.** Wykonaj kroki 2–11 poprzedniej listy oraz odsłuch w kabinie. Obejmują zapis sterowania i wyłączenia dolnych lusterek, obraz klasy II i IV w High, kamerę cofania, klakson, las w ruchu, wycieraczki, hamowanie i naczepę. Sprawdź także głos nawigacji na trasie ze skrętami. [Lista odbioru #11](ODBIOR-11.md)
6. **Kadry High.** Otwórz pary PNG sprzed i po zmianach, osobno przy bezchmurnej pogodzie i zachmurzeniu. Zapisz wynik dla każdej kamery z nazwą sceny i pogody. W Starosielcach i na Wiadukcie obejrzyj skarpę, mur i ciągłość asfaltu. Na S8 sprawdź pobocza, bariery, pola i widok kościoła w Radulach. Na styku Dojlidy–Krywlany obejrzyj trawę i pas, a na Putry znaki, wyspy, rampę i styk budynków z gruntem. Powtórz kadry Tykocina, Knyszyna-W i Kozinc z #11.

| Odcinek | Miejsca do sprawdzenia |
|---|---|
| DW669 | Paderewskiego, Bacieczki i styk Starosielce ↔ Wiadukt. Sprawdź przejazd w kierunku Krywlan. |
| S8 | Doczytanie za `s8-05` i łącznice `s8-11` ↔ `s8-12`. Sprawdź prowadzenie bezpośrednio przed rozdziałem pasów. |
| DW671 | Jeżewo ↔ Tykocin. Sprawdź oznakowanie, skrajnię zestawu i przejazd przez styk kolizji. |
| DW678, paczka 81 kafli | Krywlany ↔ Wiadukt ↔ `dw678-01`, przejazd do końca `dw678-13` i powrót. Odbierz wszystkie 14 styków i ograniczenia HGV według arkusza etapu 2 przekazanego przez lidera. |

## Do uzupełnienia przez lidera

| Pozycja | Wynik |
|---|---|
| Wariant, rewizja, hash treści i SHA paczki oraz oferty ODbL | 81 kafli (etapy 1 i 2), rewizja `c4ba86cd503d`, hash treści `326a5ef9fd32`, oferta ODbL SHA-256 `24aff831…c9a4` (5 326 565 B). Planowana paczka `kamion-0.1.0-c4ba86cd50-regions-326a5ef9fd32-win64.zip` (268 plików, 42 535,8 MB przed kompresją); SHA ZIP `UNVERIFIED` do zapisu paczki po odbiorze. |
| Komplet scen w logu playera, sucha próba pakowania i próba rozpakowania | Build 08.12 02:37: `Succeeded`, 0 błędów, 6 ostrzeżeń, 12 804 s. `build12-scope.py --mode scenes`: 81/81, `missingInLog` i `unexpectedInLog` puste. Sucha próba OK (`artifacts/build12-s25/package-build12-dry-run.txt`). Rozpakowanie `UNVERIFIED`. |
| B-218, pierwsza jazda na placu. Wynik sześciu kroków dla klawiatury i sześciu dla pada | `UNVERIFIED` |
| Szwy, ciągłość korytarzy, KRTG i cztery bramki budżetowe na danych końcowych | `UNVERIFIED` |
| High clear/overcast przed i po, lista kamer i oceny | VQA etapu 2 po reimporcie 07.12 22:40: 12 punktów × clear/overcast × bez sąsiada/z sąsiadem, fail=0; przegląd szwów integ4 i trzech UNVERIFIED bez dziur i uskoków. Uwaga: w `dk8-s8-jeroniki/edge-north` pas trawy między S8 a łącznicą (właściwość kafla). Ocena właściciela `UNVERIFIED`. |
| 34 przebiegi porównawcze #11 i dodatkowe przejazdy #12. Podać sprzęt, klasyfikację i liczbę PASS/FAIL/INVALID. | `UNVERIFIED` |

Procedura integracji, komendy i warunki pomiaru są w [planie buildu #12](BUILD-12.md).

## Próba offline · log sesji (B-228)

Zapisz godzinę startu i zdarzenia ze strefą czasową, argument `-logFile` (jeśli użyty) i identyfikator paczki. Zbierz ZIP przed następnym startem. Do porównania użyj czasu modyfikacji pliku źródłowego oraz zapisu zdarzenia lub innych szczegółów sesji w treści. Linia `[BOOT] Kamion … content=…`, jeśli jest dostępna, potwierdza użyty build razem z `build-id.json`. Dwie sesje tego samego buildu mają ten sam identyfikator.

| Przypadek | Plik do zgłoszenia | Warunek OK |
|---|---|---|
| Start domyślny | ZIP z `logs/Player.log` | Zawartość logu i czas zapisu źródła pasują do zgłaszanej sesji. |
| Start z jawnym `-logFile`, domyślny log pochodzi ze starszej sesji | ZIP oraz plik spod `-logFile` jako osobny załącznik | Czas zapisu i treść osobnego pliku pasują do sesji. W zgłoszeniu wskazano, że `logs/Player.log` w ZIP-ie pochodzi z wcześniejszego uruchomienia. |
| Brak pliku domyślnego i pliku spod `-logFile` | ZIP z `system.txt` i dostępną diagnostyką | W zgłoszeniu podano brak logu sesji, sprawdzone ścieżki i godzinę zdarzenia. W próbie `system.txt` odnotowuje brak domyślnego pliku. |

Wynik Windows PowerShell 5.1 na danych syntetycznych: **3/3 OK**. W próbie z własnym logiem `[BOOT]` był identyczny w obu plikach. Czas modyfikacji i znaczniki zdarzeń rozróżniły sesje. Odbiór na faktycznej sesji playera #12: `UNVERIFIED`. Dowody i skrypt próby znajdują się w `artifacts/codex-b228-s25/WYNIKI.md`.

## Próba offline · spójność paczki

Próba używa dwóch syntetycznych buildów Win64 z tą samą rewizją i identycznym `Kamion.exe`. Listy regionów pochodzą z kolejek bazowej, DW669/S8/DW671 i DW678. Plik `Kamion_Data/data.unity3d` zawiera sztuczną treść, a migawka nawigacji po jednej parze KNAV v2 i KRTG v2 na region.

| Pozycja | Wariant 68 kafli | Wariant 81 kafli |
|---|---|---|
| Zakres z plików konfiguracji `scripts/build12-scope.py --mode scope` | `OK`, 68 | `OK`, 81 |
| Sucha próba, pakowanie i rozpakowanie | `OK`, zgodne SHA ZIP, `SHA256SUMS.txt`, manifest paczki i dane na dysku | `OK`, te same kontrole |
| `build.json` → `build-id.json` w ZIP, ponowne liczenie hasha rozpakowanych danych | `OK`, dane `81509d8274c3` | `OK`, dane `dd5941621468` |
| Skróty startowe zgodne z syntetycznym logiem scen | `OK`, 68 skrótów regionów, 272 sceny regionów, odrzucony skrót `dw678-01` | `OK`, 81 skrótów regionów, 324 sceny regionów, odrzucony skrót spoza zakresu |
| Oferta w rozpakowanej paczce, pliki i sumy z manifestu oferty | `OK`, 68 par KNAV/KRTG i wzmianka w notices | `OK`, 81 par KNAV/KRTG i wzmianka w notices |
| Podmiana migawki ODbL i testowe potwierdzenie odbioru z drugiej paczki | `OK`, migawka odrzucona kodem 2, obcy hash treści lub oferty kodem 3 | `OK`, te same kontrole |

Przed poprawką paker akceptował cztery rozbieżności `build.json` lub `build-id.json`. Po poprawce wszystkie cztery próby kończą się kodem 2 bez utworzenia paczki. Argument `--sha` musi się zgadzać z rewizją zapisaną w `build-id.json`, jeśli plik ją podaje.

Polecenie weryfikacji offline z katalogu repozytorium:

```powershell
& 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd' -B -m pytest -q tests/dist/test_package_windows.py
```

Wyniki odnoszą się do syntetycznej próby. Odbiór rzeczywistego playera i jego oferty ODbL jest `UNVERIFIED`. Dla wybranego wariantu lider sprawdza log scen, zgodność sum po rozpakowaniu, starty i ekran **Informacje → OpenStreetMap**. Pełne hashe z próby są w `artifacts/codex-pack12-s25/pack12-after.xml`.

## Próba offline · wybór startu w Boot

Przed każdą ścieżką zacznij na profilu testowym bez zapisanego `menu.region`, w menu na monitorze, bez argumentu `scene`. Oba zakresy zawierają WorldC. Fokus jest na **Plac testowy**, a selektor pokazuje `bialystok-industrial-c`. Jeżeli profil pamięta dostępny start, selektor otworzy jego grupę i poniższe liczniki będą inne.

`↓`, `←`, `→` oznaczają pojedyncze naciśnięcia strzałek albo krzyżaka. `OK` to Enter albo dolny przycisk pada (A). `↓×3` przenosi fokus na lewą strzałkę grup. Górne strzałki zawijają listę grup i ustawiają pierwszy wpis nowej grupy. Dolne strzałki zawijają odcinki bieżącej grupy. Liczniki podają kroki **do wyświetlenia wpisu / do zatwierdzenia startu**, wliczając ostatnie `OK`. Liczby są wyliczone z kodu, bez przytrzymywania przycisków.

| Start | Sekwencja od domyślnego fokusu | 68 kafli | 81 kafli | Wpisy wyświetlane po drodze po opuszczeniu grupy bazowej |
| --- | --- | ---: | ---: | --- |
| DW669 — Bacieczki (`dw669-bacieczki`) | ↓×3 → OK ↓×2 OK | 5 / 8 | 5 / 8 | Pierwszy wpis DW669. |
| DW669 — Paderewskiego (`dw669-paderewskiego`) | ↓×3 → OK ↓ OK×2 ↓ OK | 8 / 10 | 8 / 10 | Bacieczki, Starosielce. |
| S8 — dojazd do Rzędzian (`s8-06`) | ↓×3 OK×2 ↓×2 OK | 5 / 8 | 5 / 8 | `dw678-01` jest niedostępny w wariancie 68 i dostępny w 81. Droga przez Bacieczki ma 6 / 9 kroków (↓×3 → OK×2 ↓×2 OK). |
| DW671 — wyjazd z Jeżewa (`dw671-jezewo-01`) | ↓×3 OK×2 ↓ OK×3 ↓ OK | 9 / 11 | 9 / 11 | `dw678-01` jak dla S8, potem `s8-06`, `dw671-jezewo-03`, `dw671-jezewo-02`. Droga przez Bacieczki zamiast DW678 ma 11 / 13 kroków (↓×3 → OK×2 ↓ ← OK×3 ↓ OK). |
| DW678 — Księżyno-Kolonia (`dw678-01`) | ↓×3 OK, przy 81 kaflach dodatkowo ↓×2 OK | 4 / — | 4 / 7 | W 68 wszystkie wpisy `dw678-01`–`dw678-13` pokazują „Region niedostępny w tej wersji gry”. Przycisk startu jest nieaktywny. |

Żadna z tych ścieżek nie wyświetla odcinka przejazdowego. W obu zakresach pięć takich wpisów jest w grupie bazowej „Białystok i okolice” (`bialystok-wygoda`, `dk65-monki-03`, `dk65-monki-05`, `monki-e`, `dw671-tykocin-02`). Dodatkowa próba od Placu testowego: ↓×4 → OK×21 wyświetla Wygodę (`bialystok-wygoda`, 26 kroków). Sprawdź komunikat „Odcinek tylko do przejazdu” oraz nieaktywny start. Kod nadaje status przejazdowy tylko wpisowi z wgraną sceną.

Wyniki odnoszą się do wersjonowanego katalogu i list z `scripts/build12-scope.py --stage 1|2 --mode scope`. Dostępność zależy od scen Low faktycznie zapisanych w playerze. Odbiór rzeczywistych naciśnięć, fokusu i spawnu ma status `UNVERIFIED` do próby w paczce oznaczonej `gitSha` i `contentHash`.

Źródła: [katalog](../../game/Assets/_Project/Gameplay/Resources/Regions/region_catalog.json), [kolejność i dostępność](../../game/Assets/_Project/Gameplay/GameBootstrap.cs), [selektor](../../game/Assets/_Project/UI/BootMenu.cs), [fokus](../../game/Assets/_Project/UI/Layout/UiFocus.cs), [przejścia](../../game/Assets/_Project/Input/Display/MenuNavGrid.cs), [zakresy #12](../../scripts/build12-scope.py).
