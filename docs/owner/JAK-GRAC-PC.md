# Jak grać w Kamion na PC (Windows) — instrukcja dla właściciela i testerów

[Lista kontrolna odbioru wersji nr 11](ODBIOR-11.md) · [Rozbudowa świata — nowe drogi](NOWE-DROGI.md)

Instrukcja opiera się na przeglądzie kodu z wieczora 16.11.2026 (`origin/main`, sesja 23, po scaleniu `int-stream-s23`) i zawiera późniejsze uzupełnienia. Źródła przypisań i argumentów uruchomienia podano w komentarzu na końcu pliku jako `ścieżka:linia`. **UNVERIFIED** oznacza brak potwierdzenia, a **WORKING_VALUE** oznacza wartość roboczą. Wymagań i celów wydajności nie zweryfikowano pomiarami na sprzęcie klas D74.

---

## 1. Uruchomienie

### 1.1 Folder z gotową grą (`artifacts/win/kamion-<wersja>-<sha>[-low][-regions][-dev]/`)

| Plik | Co robi |
|---|---|
| `Kamion.exe` | Gra. Bez argumentów startuje w **pełnym ekranie bez ramki** w natywnej rozdzielczości monitora (ProjectSetup.ApplyStandaloneWindowSettings), chyba że plik ustawień mówi inaczej (sekcja 3). Do przełączania między pełnym ekranem a oknem służy Alt+Enter (działanie w grze do potwierdzenia, zob. sekcja 1.5). Unity pamięta ostatni tryb ekranu. Jeśli po starszej wersji gra otwiera się w oknie, spróbuj nacisnąć Alt+Enter. |
| `Kamion-okno.cmd` | Otwiera menu startowe w oknie 1600 × 900. To jedyny skrót, który wymusza tryb okna. |
| `Kamion-<region>.cmd` | Jeden plik na **każdy region dołączony do wydania** (lista w dzienniku kompilacji), np. `Kamion-knyszyn.cmd`, `Kamion-knyszyn-w.cmd`, `Kamion-dk65-05.cmd`. Uruchamia od razu wybrany region (`-scene <region>`). Tryb ekranu działa tak samo jak w `Kamion.exe`. Wczytywanie sąsiednich kafli jest domyślnie wyłączone. |
| `Kamion-korytarz.cmd` | Rozpoczyna **ciągłą jazdę** w regionie `knyszyn` (`-stream 1`, sekcja 1.4). Tryb ekranu działa tak samo jak w `Kamion.exe`. Skrypt tworzy ten plik, gdy wydanie zawiera regiony `knyszyn` i `knyszyn-s` oraz scenę kafla `World_knyszyn-s_Tile`, potrzebną do otwarcia przejazdu. |
| `Kamion-d3d12.cmd`, `Kamion-korytarz-d3d12.cmd` | Opcjonalnie (sekcja 1.6): to samo co `Kamion.exe` / `Kamion-korytarz.cmd` z `-force-d3d12` (domyślne API = Direct3D 11, ADR 0291). Do porównań / na prośbę autora. Wariant do jazdy ciągłej jest dostępny tylko razem z `Kamion-korytarz.cmd`. |
| `build-id.json` | Skrót zawartości `Kamion_Data` — gra pokazuje go w menu, w „Informacjach” i w logu `[BOOT]`; po nim można rozpoznać wydanie. |
| `Kamion.exe.sha256`, `build.json` | Dane wydania (suma kontrolna pliku `Kamion.exe`, liczba plików, rozmiar). Suma samego `Kamion.exe` jest wspólna dla wydań korzystających z tego samego pliku startowego Unity. |

Pliki startowe tworzy `scripts/postbuild-windows.py`, uruchamiany przez `scripts/build-windows.ps1` po przygotowaniu gry.
Każdy `.cmd` przekazuje grze podane argumenty (`%*`), np. `Kamion-okno.cmd -tier Low -fps 30` albo
`Kamion-korytarz.cmd -force-d3d12`. Gotowe warianty D3D12: `Kamion-d3d12.cmd`, `Kamion-korytarz-d3d12.cmd` (sekcja 1.6).

`-scene` działa **raz na uruchomienie**: po „Menu” w jeździe zostajesz w menu startowym (log
`[BOOT] launch argument scene already used this run`), a region z pliku startowego nie uruchamia się drugi raz. Wybierz wtedy region strzałkami w menu i kliknij **Jedź w tym regionie**.

### 1.2 Paczka ZIP dla testera (ADR 0271)

Tworzy ją lider: `uv run --no-project python scripts/package-windows.py artifacts/win/<folder buildu>` →
`artifacts/dist/kamion-<wersja>-<sha>[-low][-regions][-dev][-dirty]-<skrót zawartości>-win64.zip` (+ `.sha256`, `.json`).

| W paczce | Nie ma w paczce |
|---|---|
| `Kamion.exe`, `Kamion_Data\`, `build-id.json`, `Kamion-okno.cmd` | pliki startowe z `-scene` dla regionów spoza wydania (np. `Kamion-knyszyn-w.cmd`, gdy brakuje regionu `knyszyn-w`) |
| `Kamion-<region>.cmd` — dla regionów dołączonych do wydania (bez wyjątku „deweloperskiego”; także `Kamion-knyszyn.cmd`) | |
| `Kamion-korytarz.cmd` — jeśli wydanie zawiera region `knyszyn` (skrypt pakujący sprawdza region podany w `-scene`) | |
| `README.txt` (wymagania, start, SmartScreen, ścieżki logów) | `build.json`, `Kamion.exe.sha256`, `*.pdb`, foldery `*_DoNotShip` |
| `THIRD_PARTY_NOTICES.txt`, `SHA256SUMS.txt` | |
| `collect-logs.ps1` + `Zbierz-logi.cmd` (zbieranie logów) | |

Skrypt odczytuje listę scen z dziennika kompilacji wskazanego w polu `log` pliku `build.json`. Jeśli dziennika nie ma, ustala listę na podstawie pól `regions` i `regionsFile` oraz katalogu regionów. Bez `build.json` pomija pliki startowe regionów (ADR 0271, uzupełnienie s23).

Tester:
1. Rozpakuj **całe** archiwum ZIP do zwykłego folderu i uruchom grę z tego folderu.
2. Uruchom `Kamion.exe` (pełny ekran), `Kamion-okno.cmd` (okno) albo — jeśli jest — `Kamion-korytarz.cmd` (ciągła jazda).
3. Windows może pokazać „System Windows ochronił ten komputer” (SmartScreen) — gra nie ma podpisu cyfrowego.
   Porównaj sumę kontrolną SHA-256 archiwum z sumą od autora, a następnie wybierz „Więcej informacji” → „Uruchom mimo to”.

### 1.3 Argumenty wiersza poleceń

Zapis: `Kamion.exe -nazwa wartość` (argumenty gry: zawsze para; flaga bez wartości na końcu linii jest ignorowana).
Argumenty `-screen-*`, `-window-mode`, `-force-d3d12` i `-logFile` odczytuje silnik Unity. Argument podany przy uruchomieniu ma pierwszeństwo przed zapisanym wyborem. Jeśli nie ma żadnego z nich, obowiązuje wartość domyślna.

**Dla gracza / testera**

| Argument | Wartości | Domyślnie (bez argumentu) | Uwagi |
|---|---|---|---|
| `-scene` | identyfikator regionu (np. `knyszyn`, `dk65-05`), skrót (`c` = bialystok-industrial-c, `dojlidy` = identyfikator bez `bialystok-`), albo nazwa sceny (`DrivingLab`, `WorldC`) | menu startowe | Gra wczytuje szczegółową wersję regionu, jeśli wybrano jakość **wysoka** lub **ultra** i dołączono tę wersję regionu do wydania. Argument działa raz na uruchomienie (sekcja 1.1). |
| `-stream` | `1` | wyłączone (każda inna wartość też = wyłączone) | Wczytywanie sąsiednich kafli podczas jazdy (sekcja 1.4). |
| `-tier` | `Low` / `Medium` / `High` / `Ultra` (wielkość liter dowolna) | zapisany wybór, a bez niego dobór sprzętowy (sekcja 4) | Działa do zamknięcia gry. Zapisany wybór zostaje w pliku ustawień. |
| `-fps` | liczba > 0 (np. `30`, `60`, `1000` = praktycznie bez limitu) | 60 na PC (WORKING_VALUE) albo zapisany wybór | Tylko do zamknięcia gry. |
| `-route_s` | metry od początku trasy regionu (≥ 0) | punkt startowy regionu | Gdy wskazane miejsce jest zablokowane, start przesuwa się wzdłuż trasy (log `[START]`). |
| `-route_end` | metry (> 0) | koniec trasy | Gdzie autopilot trasy łagodnie się zatrzyma. |
| `-trailer` | `solo`, `empty`/`pusta`, `24`/`24t`, `40`/`40t` | plac: zapisany wybór (pierwszy raz 24 t); region: zestaw z naczepą | `solo` = sam ciągnik. |
| `-lighting` | `clear`, `overcast`, `lowsun`, `dusk` | wybór **Oświetlenie trasy** z menu | Nieznana nazwa → ostrzeżenie w logu. |
| `-screen-fullscreen`, `-screen-width`, `-screen-height` | Unity: `0`/`1`, piksele | — | Jeśli podasz dowolny `-screen-*`, `-window-mode` albo `-popupwindow`, gra **nie** nakłada trybu ekranu z pliku ustawień (sekcja 1.5). |
| `-window-mode` | Unity (tylko Windows): `exclusive` / `borderless` | — | Rodzaj pełnego ekranu. Pliki startowe go nie podają (od alt-window-s23 korytarz bierze tryb z ustawień). |
| `-force-d3d11` / `-force-d3d12` | Unity (tylko Windows), **bez wartości** | Direct3D 11 (pierwsze na liście API, ADR 0291) | Wymusza Direct3D 11 / 12. `-force-d3d12` = opcjonalny D3D12 (sekcja 1.6). |

**Argumenty do pomiarów**

| Argument | Wartości | Domyślnie | Co robi |
|---|---|---|---|
| `-autopilot` | `route` (jedzie trasą regionu), `straight080` (prosta), `circle25` / inna wartość (okrąg na placu) | wyłączony | Autopilot do pomiarów; HUD pokazuje „AUTOPILOT (pomiar)”. |
| `-speed` | km/h | `route` 50, `straight080` 80, `circle25` 25, inny okrąg 40 | Prędkość autopilota. Przy `route` domyślnie zestaw 40 t. |
| `-shot` / `-shot_t` / `-quit_t` | plik PNG / sekundy / sekundy | brak / 20 s / brak | Zrzut ekranu po `shot_t` s i wyjście po `quit_t` s. |
| `-telemetry 1`, `-devhud 1`, `-camlog 1`, `-pc_tiers 0`, `-engine_audio el\|synth` | | wyłączone | Telemetria CSV, HUD diagnostyczny, log pozycji kamery, profile grafiki dla telefonów, zestaw dźwięku silnika. |

### 1.4 Ciągła jazda między regionami (`-stream 1`, `Kamion-korytarz.cmd`)

`Kamion-korytarz.cmd` = `Kamion.exe -scene knyszyn -stream 1 %*` (tryb ekranu z pliku ustawień, bez niego pełny ekran bez ramki).

Działanie `-stream 1` opisują ADR 0235 i 0273 (scalenie 16.11 jako `int-stream-s23`).
- Gra odczytuje ten argument przy każdym rozpoczęciu jazdy w regionie (także regionu wybranego potem z menu w tym samym uruchomieniu).
  Bez niego region kończy się jak dotąd: zamknięcie drogi i komunikat „Koniec mapy za ok. 250 m: droga zamknięta,
  zwolnij”.
- Ciągła jazda działa, gdy region startowy jest na liście połączeń kafli, a wydanie zawiera scenę co najmniej jednego sąsiedniego kafla (`World_<id>_Tile` lub `World_<id>_High_Tile` dla szczegółowej wersji regionu). Log informuje o włączeniu przez `[STREAM] on: start <region>, …` lub o braku ciągłej jazdy przez `[STREAM] off: …`.
- Gra wczytuje sąsiednie kafle podczas jazdy w promieniu ok. **400 m** (25 m/s × (8 + 1 + 1) s + 150 m; WORKING_VALUE),
  najwyżej **4 kafle** naraz, w budżecie pamięci świata PC: Low 640 / Medium 800 / High 1450 / Ultra 2000 MB
  (WORKING_VALUE). Gdy sąsiedni kafel się wczyta, znika blokada na wspólnej drodze. Jeśli wydanie nie zawiera sąsiedniego kafla, droga pozostaje zamknięta.
- Gra wczytuje szczegółowe wersje kafli, jeśli jazda zaczęła się w scenie `_High` (jakość **wysoka** lub **ultra** i scena High dołączona do wydania). Przy jakości **niska** lub **średnia** gra wczytuje uproszczone wersje kafli (Low).
- Autopilot (`-autopilot route`) przejeżdża między kaflami, jeśli początek trasy na sąsiednim kaflu jest oddalony od końca bieżącej trasy o najwyżej 3 m.

**Kafle w grafie** (`tile_graph.json`, 21 kafli = 21 regionów katalogu):

| Łańcuch trasy | Kafle |
|---|---|
| główny (17 kafli, = zestaw `d67`) | bialystok-industrial-c → bialystok-maczka → bialystok-kleeberga → bialystok-knyszynska → dk65-01 … dk65-11 → knyszyn-s → knyszyn |
| boczny (2 kafle) | knyszyn-w → dk65-monki-01 |
| bez łańcucha | dw671-tykocin-01 (sąsiaduje z knyszyn-w, knyszyn-s, narożnikiem z knyszyn), bialystok-dojlidy (bez sąsiadów) |

**Przerwy (z danych w `origin/main`):**
- **bialystok-dojlidy** nie ma w grafie żadnego sąsiada. Można go uruchomić jako osobny region.
- **knyszyn ↔ knyszyn-w**: kafle mają wspólną krawędź, ale trasa knyszyn kończy się na Rynku (nie na krawędzi
  kafla), dlatego autopilot nie może przejechać między nimi. Droga na zachód (DK65, ul. Obozowa) może się otworzyć podczas ręcznej jazdy, jeśli wydanie zawiera scenę kafla `knyszyn-w`. Do uruchomienia `Kamion-korytarz.cmd` potrzebne są regiony `knyszyn` i `knyszyn-s` oraz scena kafla `knyszyn-s`.
  Przejazd przez to połączenie wymaga sprawdzenia (**UNVERIFIED**).
- **dw671-tykocin-01**: trasa zaczyna się na krawędzi z knyszyn-w, ale trasa knyszyn-w wychodzi na północ (do Moniek)
  więc autopilot nie może przejechać między nimi. Możliwość ręcznego przejazdu zależy od dostępności sąsiedniego kafla i wymaga sprawdzenia (**UNVERIFIED**).
- **Końce mapy**: dk65-monki-01 (krawędź zachodnia, „next lattice tile (-10,9) not built”), dw671-tykocin-01
  (krawędź południowa, „(-9,6) not built”) — tam „Koniec mapy”.
- Region zaimportowany przed ADR 0235 nie ma sceny `_Tile`, więc droga do niego pozostaje zamknięta.
  Które sceny `_Tile` istnieją, zależy od lokalnego importu (`_Generated/`, poza gitem) — z repo nie da się tego ustalić.
- Pierścienia Mońki / Tykocin (world2: dk65-monki-02…07, monki, dw671-tykocin-02…09, tykocin) **nie ma** w `origin/main`
  (katalog regionów ma 21 regionów).

Jedyny pomiar przejazdu (HANDOVER 16.11 16:5x): knyszynska → dk65-01 → 02 → 03, 0 zamkniętych przejazdów między kaflami.

Aby rozpocząć ciągłą jazdę z innego regionu, użyj np. `Kamion-dk65-05.cmd -stream 1` albo `Kamion.exe -scene dk65-05 -stream 1`. Tryb ekranu jest taki sam w obu przypadkach (zob. sekcja 1.5).

W trybie jazdy ciągłej pełna mapa pozwala też szukać ofert przewozu. Dostępność zależy od miejsca odbioru,
zestawu, zawartości wydania i wyniku planowania GPS. Zobacz [szukanie przewozu](#27-szukanie-przewozu-na-pełnej-mapie).

### 1.5 Pełny ekran i okno

| Start | Tryb |
|---|---|
| `Kamion.exe` bez argumentów | z pliku ustawień (sekcja 3), a bez pliku — projekt: `fullscreenMode: 1` (bez ramki, rozdzielczość natywna) |
| `Kamion-okno.cmd` | okno 1600 × 900 (`-screen-fullscreen 0 -screen-width 1600 -screen-height 900`) |
| `Kamion-<region>.cmd`, `Kamion-korytarz.cmd`, `Kamion-*-d3d12.cmd` | jak `Kamion.exe` (bez `-screen-*`; `-force-d3d12` nie zmienia trybu ekranu, ale na D3D12 „pełny ekran” wybrany w menu działa jako bez ramki — sekcja 1.6) |

- Z dowolnym `-screen-*` / `-window-mode` / `-popupwindow` gra przy starcie **pomija** tryb ekranu z pliku ustawień.
- W wydaniu z 16.11 właściciel zgłosił, że okna 1600 × 900 nie dało się powiększyć przez przeciąganie. Jeśli okno jest zablokowane, zmień tryb w menu (sekcja 3) albo uruchom `Kamion.exe`. Obecna konfiguracja projektu pozwala zmieniać rozmiar okna (`resizableWindow: 1`).
- **Alt+Enter**: w projekcie `allowFullscreenSwitch: 1` — wg dokumentacji Unity to pozwala przełączać pełny ekran /
  okno skrótem systemowym. W grze Kamion jeszcze tego nie sprawdzono (**UNVERIFIED**), podobnie jak to, czy zmiana trafia do
  pliku ustawień.
- Aby zapisać ustawienia ekranu, otwórz **Ustawienia → Grafika** w menu startowym. Wybierz **Tryb ekranu** (**w oknie**, **bez ramki** lub **pełny ekran**) oraz **Rozdzielczość** i kliknij **Zastosuj** (sekcja 3).

### 1.6 Direct3D 11 domyślnie, Direct3D 12 opcjonalnie (`-force-d3d12`, ADR 0291)

Od decyzji właściciela 18.11.2026 (ADR 0291) lista API grafiki Windows jest ustawiana kodem
(`ProjectSetup.ApplyWindowsGraphicsApis`): **Direct3D 11, potem Direct3D 12**. Zwykły start (`Kamion.exe`, wszystkie
pliki startowe bez `-d3d12`) = D3D11; w `Player.log` linia `Direct3D:` / `Version:  Direct3D 11.0 …`.

- Powód: 16.11 gra uległa awarii u właściciela na D3D12 (`d3d12: Device failed error (887a0001)` z `Present`, pełny ekran
  wyłączny; `docs/reports/CRASH-2026-11-16-d3d12.md`), a pomiar 18.11 na GTX 1070 (`artifacts/d3d-ab/`) dał D3D11
  171–190 kl./s bez limitu vs D3D12 153–157, mniej pamięci, 0 awarii przy wychodzeniu z gry na obu API (3 + 3 cykle).
- `Kamion-d3d12.cmd` (menu) i `Kamion-korytarz-d3d12.cmd` (jazda ciągła) uruchamiają to samo z `-force-d3d12` —
  do porównań albo na prośbę autora; inne starty: dopisz argument, np. `Kamion-knyszyn.cmd -force-d3d12`.
- Aby ograniczyć ryzyko awarii na D3D12 (crash-diag-s23), gra po wybraniu w menu opcji **pełny ekran** uruchamia tryb **bez ramki**. Na potrzeby testów argument `-allow-exclusive-d3d12` pozwala włączyć wyłączny tryb pełnoekranowy. Na D3D11 tryb wyłączny działa normalnie.
- Awaria przy zamykaniu gry (przypadek B z raportu 16.11) występowała na obu API — wybór D3D11 nie rozwiązuje tego problemu.
- W zgłoszeniu podaj, czy był `-force-d3d12`.

---

## 2. Sterowanie

Podczas jazdy możesz korzystać jednocześnie z klawiatury, pada o układzie Xbox lub PlayStation oraz kierownicy USB. Przypisania klawiszy i przycisków pada możesz zmienić w grze (sekcja 2.5). Gdy otworzysz menu lub ustawienia, klawiatura i pad służą do poruszania się po menu, a sterowanie pojazdem jest wstrzymane.

### 2.1 Jazda

| Akcja | Klawiatura | Pad | Kierownica (profil G29 — UNVERIFIED) |
|---|---|---|---|
| Gaz | W lub ↑ | prawy spust | pedał gazu |
| Hamulec | S lub ↓ | lewy spust | pedał hamulca |
| Kierownica | A / D lub ← / → (skręt narasta stopniowo, kierownica sama wraca do środka) | lewa gałka (poziomo) | obrót kierownicy |
| Hamulec postojowy | Spacja | przycisk dolny (Xbox A) | przycisk `button1` |
| Jazda (D) | 1 | przycisk lewy (X) | — |
| Luz (N) | 2 | przycisk prawy (B) | — |
| Wsteczny (R) | 3 | środkowy lewy (Back/Select) | bieg R na dźwigni w układzie H |
| Bieg w górę | E | prawy przycisk górny (RB) | prawa łopatka (`button5`) |
| Bieg w dół | Q | lewy przycisk górny (LB) | lewa łopatka (`button6`) |
| Ręczny / automatyczny | M | — (do przypisania) | — |
| Zwalniacz: mocniej | X | krzyżak w dół | `button2` |
| Zwalniacz: słabiej | Z | wciśnięcie lewej gałki | `button3` |
| Tempomat zjazdu | B | — (do przypisania) | — |

#### Pierwsza jazda na placu

W menu wybierz **Plac testowy**. Do ćwiczenia użyj zestawu ze sprzęgniętą naczepą i wolnego fragmentu placu. Zacznij po zamknięciu ustawień i innych paneli. Poniżej są domyślne przypisania. Jeśli je zmieniono, sprawdź je w sekcji 2.5. Gdy w kabinie trudno odczytać prędkość lub bieg, przełącz kamerę na widok zza ciężarówki (C, Tab lub górny przycisk pada).

| Krok | Klawiatura | Pad | Po czym poznasz, że się udało |
|---|---|---|---|
| 1. Rozpoznaj postojowy | Bez naciskania klawiszy | Puść spusty i gałki | Zestaw stoi, prędkościomierz pokazuje 0 km/h, wskazanie biegu zaczyna się od D i świeci czerwona kontrolka **POSTOJOWY**. |
| 2. Zwolnij postojowy | Przytrzymaj S lub ↓ i raz naciśnij Spację | Przytrzymaj lewy spust i raz naciśnij dolny przycisk | **POSTOJOWY** gaśnie. Zestaw nadal stoi na hamulcu roboczym. |
| 3. Rusz | Puść hamulec i krótko naciśnij W lub ↑ | Puść lewy spust i lekko wciśnij prawy | Zestaw rusza do przodu, a prędkościomierz wskazuje ponad 0 km/h. |
| 4. Skręć | Przy małej prędkości naciśnij krótko A lub D (albo ← lub →), potem puść | Wychyl lekko lewą gałkę w wybraną stronę, potem puść | Tor ciągnika zakrzywia się w wybraną stronę i naczepa podąża za nim bez kontaktu z przeszkodą. |
| 5. Zatrzymaj zestaw | Puść gaz i przytrzymaj S lub ↓ | Puść prawy spust i przytrzymaj lewy | Prędkościomierz wskazuje 0 km/h i zestaw przestaje się przesuwać względem oznaczeń placu. |
| 6. Zabezpiecz zestaw | Nadal trzymaj hamulec, wybierz luz klawiszem 2 i raz naciśnij Spację, potem puść hamulec | Nadal trzymaj lewy spust, wybierz luz prawym przyciskiem i raz naciśnij dolny, potem puść spust | Wskazanie zmienia się na N i zapala się **POSTOJOWY**. Po zwolnieniu hamulca roboczego zestaw nadal stoi. |

### 2.2 Światła, sygnały, wycieraczki i naczepa

| Akcja | Klawiatura | Pad | Kierownica (G29, UNVERIFIED) | Mysz |
|---|---|---|---|---|
| Kierunkowskaz w lewo | `,` (przecinek) | krzyżak w lewo | — | — |
| Kierunkowskaz w prawo | `.` (kropka) | krzyżak w prawo | — | — |
| Światła awaryjne | H | krzyżak w górę | `button4` | — |
| Klakson | K | wciśnięcie prawej gałki | — | przytrzymaj lewy przycisk myszy na przycisku **Klakson** na ekranie jazdy |
| Tryb wycieraczek (wył. → przerywane → 1 → 2 → wył.) | `U` | brak domyślnego przycisku, patrz sekcja 2.5 | — | — |
| Sprzęganie naczepy (przygotowanie do sprzęgnięcia lub rozprzęgnięcie) | **T** | — (do przypisania) | — | — |
| Podpory naczepy | G | — (do przypisania) | — | — |

### 2.3 Kamera i widok

| Akcja | Klawiatura | Pad | Mysz |
|---|---|---|---|
| Zmiana kamery (kabina → widok zza ciężarówki → widok dookoła pojazdu) | **C** lub Tab | przycisk górny (Y) | — |
| Rozglądanie | — | prawa gałka | przeciągnij po ekranie (który przycisk myszy — UNVERIFIED) |
| Przybliżenie | — | — | kółko myszy |
| Okienka lusterek (włączanie i wyłączanie) | L | — (do przypisania) | — |
| HUD: tryb rozszerzony (przełącza tryb podstawowy i rozszerzony) | I | — (do przypisania) | — |
| Kamera cofania (włącz ręcznie) | V | — (do przypisania) | — |
| Potwierdzenie rozładunku, potem następne zlecenie | Enter | przycisk kamery (domyślnie Y); poza tą chwilą zmienia kamerę | przycisk na ekranie |
| Pełna mapa, a bez kursu lista zleceń | Enter | — | kliknięcie minimapy (dokładny gest **UNVERIFIED**), kółko myszy zmienia przybliżenie |

Kamera cofania włącza się też sama na biegu R.

### 2.4 Menu

| Akcja | Klawiatura | Pad | Mysz |
|---|---|---|---|
| Menu / wstecz (w jeździe: zamyka mapę, potem ustawienia, potem wraca do menu startowego) | Esc | środkowy prawy (Start) | przycisk „Menu” w HUD |
| Poruszanie się po menu | strzałki, Tab | krzyżak, lewa gałka | najechanie |
| Wybór | Enter | przycisk dolny (A) | klik |
| Zamknięcie ustawień PC (jak **Anuluj**) | Esc | przycisk prawy (B) | „Anuluj” albo prawy przycisk myszy |
| Przełączanie zakładek (Grafika, Sterowanie, Dźwięk, Rozgrywka, Lusterka) | Q / E | LB / RB | klik zakładki |
| Przewijanie ekranu „Informacje” | ↑ / ↓, PgUp / PgDn | prawa gałka, krzyżak góra/dół | kółko |

Esc i Start pada mają stałe funkcje. Skrót klaksonu możesz zmienić w przypisaniach.

Przyciski na ekranie jazdy, np. **Menu** i **Ustaw na starcie**, obsługuje się myszą.

### 2.5 Zmiana przypisań klawiszy i przycisków pada

Już na ekranie startowym (Boot) możesz wejść w **Ustawienia → Sterowanie → Przypisania klawiszy i pada…**.
Podczas jazdy ten sam panel otworzysz przez **Panel → Ustawienia → Przypisania i czułość…**.

- Wybierz stronę **Klawiatura** lub **Pad**. Kliknij przypisanie i naciśnij nowy klawisz lub przycisk.
- Aby przypisać wycieraczki do pada, wybierz **Pad**, znajdź **Tryb wycieraczek**, kliknij kreskę **—** i naciśnij wolny przycisk pada.
- Aby anulować zmianę, naciśnij Backspace na klawiaturze lub Start na padzie. Po 10 s bez naciśnięcia gra sama anuluje zmianę. Klawisz Esc jest zarezerwowany do obsługi menu.
- Gra ostrzega, gdy wybrany klawisz lub przycisk jest już przypisany do innej akcji.
- Przycisk **Przywróć domyślne** działa na otwartej stronie.
- Na stronie **Pad** możesz zmienić **Martwą strefę gałki**, **Krzywą gałki (1 = liniowa)** i **Skręt przy prędkości**. Na stronie **Klawiatura** znajdziesz **Szybkość skrętu** i **Skręt przy prędkości**.
- Przypisania i czułość zapisują się od razu w pliku `input_bindings.json` w folderze danych gry (sekcja 5).

#### Ciężarówka nie rusza po dodaniu gazu

Sprawdź sygnały w poniższej kolejności. Jeśli występuje kilka naraz, po wykonaniu działania przejdź do następnego wiersza.

| Objaw | Sygnał w grze | Działanie |
|---|---|---|
| Gaz i polecenia jazdy nie działają, a klawisze lub przyciski obsługują panel. | Na ekranie są otwarte ustawienia lub przypisania. | Puść gaz i zamknij wszystkie otwarte panele przyciskiem **Zamknij**. Po powrocie do jazdy ponów polecenie. |
| Gaz nie napędza zestawu mimo zamknięcia paneli. | Wskaźnik wybieraka na desce pokazuje **N**. | Na postoju przytrzymaj hamulec roboczy. Użyj aktualnego przypisania **Jazda (D)** i sprawdź, czy wybierak pokazuje **D**. |
| Zestaw stoi mimo wybrania **D** i próby ruszenia. | Czerwone **P** świeci lub miga. HUD może pokazać **POSTOJOWY** lub **ZWOLNIJ POSTOJOWY**. | Na postoju przytrzymaj hamulec roboczy i raz użyj aktualnego przypisania **Hamulec postojowy**. Gdy **P** zniknie i droga jest wolna, zwolnij hamulec roboczy i łagodnie dodaj gazu. |

Po zmianie sterowania sprawdź odpowiedni wiersz w **Przypisania i czułość…** na stronie **Klawiatura** lub **Pad**. Użyj widocznego przypisania. **—** oznacza wolne pole. Jeśli w wierszu jest drugi klawisz, możesz go użyć. Jeśli wszystkie pola akcji na tej stronie są puste, nadaj przypisanie lub użyj przypisanej akcji na drugim urządzeniu. Potem zamknij panele i wróć do jazdy.

### 2.6 Kierownica, pedały i dźwignia zmiany biegów w układzie H

- Gra rozpoznaje urządzenie po identyfikatorze USB lub nazwie. Dostępne są profile dla modeli Logitech G29, G920, G923, Thrustmaster T300, T150,
  Fanatec CSL i profil ogólny. **Wszystkie przypisania osi i przycisków w profilach są UNVERIFIED** (nikt nie
  sprawdził ich na sprzęcie).
- Zakres obrotu w grze: 270–900°, domyślnie z profilu **540°**. **W grze nie ma ekranu ustawień kierownicy**
  (zakres, kalibracja) — ustawienia istnieją tylko jako zapis w rejestrze Unity (`controls.wheel`).
- Bez kalibracji gra przyjmuje, że przy pierwszym odczycie kierownica jest na wprost, a pedały są puszczone. Zakres ustala podczas ruchu kierownicy i pedałów. Trzymaj koło prosto
  i nie wciskaj pedałów przy starcie sceny.
- **Kierownica nie stawia oporu (force feedback)**. Gra oblicza siłę, ale jeszcze nie przekazuje jej do urządzenia.
- Dźwignia w układzie H (G29/G920/G923) ma biegi 1–6 i wsteczny. Przełącznik zakresu (`button7`) dodaje biegi 7–12. Luz włącza się po 0,6 s poza pozycją biegu. Jeśli przesuniesz dźwignię od razu o kilka biegów, skrzynia zmieni bieg tylko o jeden.
- Sprzęgło (pedał) jest odczytywane, wpływ na jazdę — UNVERIFIED (skrzynia zautomatyzowana).
- Kierownica dotykowa (telefon, D70): domyślnie 270°, w „Ustawieniach sterowania” 180–900° co 90°. Na PC nie dotyczy
  kierownicy USB.

### 2.7 Szukanie przewozu na pełnej mapie

1. W trybie jazdy ciągłej zatrzymaj zestaw w granicach placu odbioru. Otwórz pełną mapę, klikając minimapę.
   W czasie sprawdzania może pojawić się napis **Sprawdzanie ofert…**. Jeśli zestaw się przemieścił lub zmienił,
   zamknij mapę i otwórz ją ponownie po zatrzymaniu.
2. Po sprawdzeniu klikaj przycisk **Cel trasy** w lewym górnym rogu. Przycisk zmienia aktywny cel przy każdym kliknięciu.
   Dostępne przewozy pojawiają się po zwykłych celach korytarza pod nazwą ładunku i miejsc przewozu.
   **Cel trasy: brak** oznacza, że w tej chwili nie wybrano celu.

Po otwarciu mapy sprawdź komunikat pod przyciskiem **Cel trasy**.

- **Dostępna oferta przewozu.** Klikaj **Cel trasy**, aż zobaczysz nazwę kursu.
- **Brak ofert przewozu w tym wydaniu.** Wybierz zwykły cel. Gra wymaga zatwierdzonego przewozu i wszystkich wymaganych scen etapu oraz korytarza.
- **Jesteś poza placem odbioru.** Podjedź do punktu odbioru i ponownie otwórz mapę.
- **Na tym placu potrzebujesz innego zestawu.** Podepnij naczepę z wymaganym wariantem ładunku i otwórz mapę ponownie.
- **Nie udało się wyznaczyć trasy przewozu.** GPS sprawdza wszystkie odcinki. Sprawdź ograniczenia dla swojego zestawu.

Po zmianie naczepy oferta może zniknąć z listy, choć wybrany kurs pozostaje aktywny.
Jeśli **Cel trasy** jest nieaktywny, wybierz **Wyczyść trasę**, a potem **Cel trasy**, aby wrócić do zwykłych celów.

Jeśli po rozpoczęciu przewozu GPS nie może wyznaczyć dozwolonej dalszej trasy, np. po zmianie masy zestawu,
kończy prowadzenie dla tego przewozu. Na pełnej mapie zobaczysz **Przewóz przerwany** oraz
**Brak dozwolonej trasy dla tego zestawu**. Sprawdź ograniczenia oraz konfigurację zestawu. Wróć na plac odbioru
z właściwym zestawem i ponownie otwórz mapę, aby sprawdzić dostępność oferty. Możesz też wybrać zwykły cel korytarza.

---

## 3. Ustawienia PC (ADR 0270, zakładki ADR 0283)

Na PC otwórz **Ustawienia** w menu startowym. Zakładki **Grafika**, **Sterowanie**, **Dźwięk**, **Rozgrywka** i **Lusterka** możesz przełączać klawiszami Q i E, przyciskami LB i RB na padzie lub myszą. Większość zmian zaczyna działać po kliknięciu **Zastosuj**. Możesz je odrzucić przyciskiem **Anuluj**, klawiszem Esc, przyciskiem B na padzie albo prawym przyciskiem myszy. **Przywróć domyślne** wczytuje ustawienia początkowe **otwartej zakładki**. Przypisania klawiszy i pada
zapisują się od razu (sekcja 2.5). Po zmianie trybu ekranu gra pyta „Zachować nowy tryb
ekranu?” i po **15 s** bez odpowiedzi wraca do poprzedniego.

| Ustawienie | Wybór | Domyślnie |
|---|---|---|
| Rozdzielczość | lista monitora | natywna |
| Tryb ekranu | w oknie / bez ramki / pełny ekran | bez ramki |
| Synchronizacja pionowa | wyłączona / włączona | wyłączona (gdy włączona, limit klatek jest wyszarzony) |
| Limit klatek | 30 / 60 / 75 / 120 / 144 / bez limitu | 60 |
| Jakość grafiki | auto / niska / średnia / wysoka / ultra | auto (pokazuje, co wybrało, np. „auto (wysoka)”) |
| Skala HUD | 80–140 % co 10 % | 100 % |
| Jednostki prędkości | tylko km/h | km/h |
| Głośność ogólna / Silnik / Otoczenie / Sygnały kabiny | 0–100 % co 5 % | 100 % |
| Rozgrywka → Tryb HUD | podstawowy / rozszerzony (podczas jazdy także klawisz I) | podstawowy |
| Rozgrywka → HUD w kabinie | auto / pasek / tylko ostrzeżenia (auto: gdy w kabinie działają zegary, zostają ostrzeżenia i kierunkowskazy) | auto |
| Rozgrywka → Sterowanie dotykowe | auto / zawsze / nigdy | auto |
| Lusterka → Okienka lusterek | wyłączone / włączone (też klawisz L) | włączone |
| Lusterka → Dolne okienka (klasa IV) | wyłączone / włączone. Po wyłączeniu dolne okienka znikają | włączone |
| Lusterka → Rozmiar | 30–60 % wysokości ekranu co 2 % | 42 % (WORKING_VALUE) |
| Lusterka → Położenie w pionie / Odstęp od krawędzi | 0–100 % co 10 % (podgląd układu w zakładce) | 0 % / 0 % |
| Lusterka → Na zewnątrz / do środka oraz W dół / w górę | ±6° / ±3° co 0,5° (obraca widok obu lusterek głównych) | 0° / 0° |

Plik: `settings_pc.json` w folderze danych gry. Argumenty `-tier` i `-fps` zastępują zapisane ustawienia do zamknięcia gry.

W menu startowym możesz też od razu zmienić **Oświetlenie trasy** (Pochmurno / Niskie słońce / Zmierzch), **Jakość grafiki** (niska / średnia / wysoka / ultra) i **Limit klatek** (30 FPS / 60 FPS). Gra zapisuje te zmiany od razu.

W menu startowym otwórz **Ustawienia → Sterowanie → Kierownica, pedały, kamera…**. Podczas jazdy wybierz **Panel → Ustawienia**. Zmiany w tym panelu działają i zapisują się od razu. Dostępne są m.in. **Czułość rozglądania**, **Pole widzenia** (45–75°), **Ruch głowy** i **Dźwięki** (**synteza** lub **nagrania**). Sekcje **KIEROWNICA DOTYKOWA** i **STEROWANIE PRZECHYŁEM** dotyczą sterowania na telefonie.

W tym samym panelu możesz zmienić widoczność przycisków i kierownicy na ekranie. Otwórz **STEROWANIE DOTYKOWE I EKRAN → Pokazuj**.

| Wybór | Działanie |
|---|---|
| **auto** (domyślnie) | telefon: zawsze widoczne; PC: ukryte, pokazują się dopiero po pierwszym dotknięciu ekranu dotykowego w tej sesji |
| zawsze | zawsze widoczne (kierownica, pedały, R/N/D, dźwignia, kierunkowskazy na ekranie; HUD w układzie dotykowym) |
| nigdy | zawsze ukryte (HUD w układzie monitora) |

Zapis od razu w rejestrze Unity (PlayerPrefs `ui.touchControls`), nie w `settings_pc.json`. Jeśli na PC bez ekranu
dotykowego widzisz kierownicę i pedały na ekranie, masz zapisane „zawsze” (tak było u właściciela 16.11) — ustaw
**auto** albo **nigdy**. Obok znajdziesz ustawienie **Skala HUD (monitor)**.

---

## 4. Wymagania sprzętowe (D74) i wybór jakości grafiki

Wymagania i cele wydajności są wartościami roboczymi (**WORKING_VALUE**). Nie zweryfikowano ich na sprzęcie klasy minimalnej ani zalecanej.

| | Minimalne | Zalecane |
|---|---|---|
| System | Windows 10 64-bit | Windows 10 64-bit |
| Procesor | Intel Core i5-6400 / AMD Ryzen 3 1200 | Intel Core i5-9600 / AMD Ryzen 5 3600 |
| Grafika | NVIDIA GTX 660 / AMD RX 460 / Intel HD 630 (2 GB VRAM) | NVIDIA GTX 1660 / AMD RX 590 |
| Pamięć | 8 GB RAM | 12 GB RAM |
| Dysk | ≤ 25 GB | ≤ 25 GB |
| Cel | jakość **niska**, 1080p, 30 kl./s | jakość **wysoka**, 1080p, 60 kl./s |

Co wybiera **auto** (przy pierwszym starcie, bez zapisanego wyboru):

| Warunek (po kolei) | Jakość grafiki |
|---|---|
| renderowanie programowe albo zintegrowana grafika (np. Intel HD) | niska |
| RAM < 7000 MB | niska |
| nieznana ilość pamięci karty graficznej (VRAM) | średnia |
| VRAM < 3500 MB | niska |
| VRAM < 5500 MB | średnia |
| VRAM ≥ 5500 MB i RAM ≥ 11000 MB | wysoka (przy RAM < 11000 MB → średnia) |
| wybór ręczny | ultra |

Rada dla testera: zacznij od **auto**. Jeśli gra traci płynność lub liczba klatek na sekundę spada poniżej celu, wybierz jakość o jeden poziom niższą.
Ustawienie **ultra** jest przeznaczone dla mocnej karty graficznej. Jedyny pomiar wykonano na komputerze deweloperskim z kartą RTX 5070 w rozdzielczości 1920 × 1080, podczas postoju. Wyniki to 535 kl./s przy jakości **niska**, 379 przy **średnia**, 334 przy **wysoka** i 194 przy **ultra**. Klasy sprzętowe D74 nadal wymagają osobnych pomiarów.

---

## 5. Logi, dane i zrzuty

| Co | Gdzie |
|---|---|
| Log gry (bieżący i poprzedni) | `%USERPROFILE%\AppData\LocalLow\woogitsugames\Kamion\Player.log`, `Player-prev.log` |
| Diagnostyka klatek | ten sam folder, podfolder `diag\` (`frametimes.csv`, `summary.json`; przy `-camlog 1` też `campose.csv`) |
| Ustawienia | ten sam folder: `settings_pc.json`, `input_bindings.json` (lokalizacja wynika z dokumentacji Unity i wymaga potwierdzenia w gotowej grze, **UNVERIFIED**) |
| Raporty awarii Unity | `%TMP%\woogitsugames\Kamion\Crashes\` (zwykle `%LOCALAPPDATA%\Temp\…`) |
| Zrzut pamięci Windows (WER) | `%LOCALAPPDATA%\CrashDumps\Kamion.exe.<pid>.dmp` — tylko gdy w Windows włączone lokalne zrzuty (klucz rejestru `LocalDumps`; wg Microsoft domyślnie wyłączone, domyślny folder właśnie ten). U właściciela 16.11 taki plik powstał. |

**Zbieranie logów:** uruchom `Zbierz-logi.cmd` z folderu gry. Na pulpicie powstaje archiwum ZIP zawierające `Player.log`,
`Player-prev.log`, `diag\`, 5 najnowszymi zrzutami awarii i `system.txt` (Windows, procesor, RAM, karta graficzna,
monitory, wolne miejsce, suma kontrolna `Kamion.exe`). Nazwa użytkownika i komputera są zamieniane na `<user>` / `<pc>`. Archiwum pozostaje na komputerze do czasu ręcznego wysłania. Wolniejsza, pełniejsza wersja: `powershell -NoProfile -ExecutionPolicy Bypass -File collect-logs.ps1 -DxDiag`.
Zrzuty awarii (`*.dmp`) **nie są anonimizowane** (mogą zawierać nazwę użytkownika Windows); bez nich:
`Zbierz-logi.cmd -NoCrashes`.

`Zbierz-logi.cmd` dołącza też zrzuty Windows `%LOCALAPPDATA%\CrashDumps\Kamion*.dmp`: 2 najnowsze, każdy do 1 GB
(większe i starsze tylko wypisuje w `system.txt` — wtedy dołącz plik ręcznie); `-NoCrashes` pomija także je.
Do ustawienia liczby, rozmiaru i folderu zrzutów służą parametry `-MaxDumps`, `-MaxDumpMB` i `-DumpDir`. Zrzuty Windows również nie są anonimizowane.

Jeśli gra została uruchomiona z `-logFile "ścieżka do pliku"`, dołącz ten plik do zgłoszenia obok ZIP-a. Kolektor szuka logów w domyślnym katalogu, więc jego `Player.log` może pochodzić ze starszej sesji. Przy kolejnych próbach nadawaj własnemu logowi unikatową nazwę.

Zapisz godzinę startu i zdarzenia. W źródłowym pliku sprawdź czas ostatniego zapisu względem tej sesji oraz poszukaj w treści znacznika zdarzenia lub informacji o ostatniej próbie. Porównaj też `[BOOT] Kamion … content=…` z używaną paczką, jeśli log zawiera tę linię. Zgodny identyfikator buildu może występować w wielu sesjach. Czas utworzenia ZIP-a wskazuje moment zbierania. Przed wysłaniem otwórz własny załącznik i przejrzyj dane osobowe, ponieważ kolektor anonimizuje pliki wewnątrz swojego ZIP-a. Jeśli logu z tej sesji nie ma albo nie da się go powiązać ze zdarzeniem, podaj to w zgłoszeniu i dołącz ZIP z dostępną diagnostyką oraz godzinę awarii.

### 5.1 Co wraca po restarcie

Po ponownym uruchomieniu gry na tym samym profilu Windows preferencje są odczytywane przy starcie, a rozpoczęcie jazdy tworzy nową sesję. Poniżej opisano zachowanie na podstawie kodu.

| Dane | Co zastaniesz po restarcie | Zapis w kodzie |
|---|---|---|
| Ustawienia PC | Wracają zapisane ustawienia ekranu, grafiki, dźwięku i skali HUD. Argumenty ekranu, jakości i limitu klatek mogą mieć pierwszeństwo w danym uruchomieniu (sekcje 1.3 i 1.5). W tej wersji **Zastosuj** zapisuje tryb ekranu przed dialogiem potwierdzenia. Przerwanie procesu w trakcie odliczania może więc zostawić nowy tryb na kolejny start. | `settings_pc.json`. [PcSettingsPanel.Apply i RevertDisplay](../../game/Assets/_Project/UI/Settings/PcSettingsPanel.cs), [PcSettingsRuntime.Commit i ApplyAtStartup](../../game/Assets/_Project/UI/Settings/PcSettingsRuntime.cs), [PcSettingsStore.Save i Load](../../game/Assets/_Project/Core/Settings/PcSettingsStore.cs) |
| Preferencje interfejsu i sterowania | Wracają zapisane ustawienia HUD, lusterek, sterowania dotykowego i oświetlenia z menu. Obsługa kierownicy odczytuje też istniejącą konfigurację z profilu. | Preferencje Unity (`PlayerPrefs`). [HudPreferences.Set](../../game/Assets/_Project/Input/Display/HudPreferences.cs), [UiPreferences](../../game/Assets/_Project/Input/Display/TouchControlsPolicy.cs), [ControlSettings.Save](../../game/Assets/_Project/Input/ControlSettings.cs), [StartMenuOptions](../../game/Assets/_Project/UI/StartMenuOptions.cs), [WheelSettings.Save i Load](../../game/Assets/_Project/Input/WheelSettings.cs) |
| Przypisania i czułość klawiatury oraz pada | Wracają zapisane zmiany. Panel przypisań zapisuje je od razu, także gdy główny panel ustawień czeka na **Zastosuj**. | `input_bindings.json`. [InputBindingsPanel.OpenSaved](../../game/Assets/_Project/UI/InputBindingsPanel.cs), [PcInputBridge.Save](../../game/Assets/_Project/Gameplay/PcInputBridge.cs), [InputBindingsStore](../../game/Assets/_Project/Input/InputBindingsStore.cs) |
| Głos GPS | Wraca ustawienie **Głos nawigacji GPS** zapisane przez **Zastosuj**. Komunikaty są wyznaczane podczas nowej jazdy. | Pole `volumes.gpsVoice` w `settings_pc.json`. [PcSettingsPanel.Apply](../../game/Assets/_Project/UI/Settings/PcSettingsPanel.cs), [PcSettingsRuntime.ApplyAudio](../../game/Assets/_Project/UI/Settings/PcSettingsRuntime.cs), [ADR 0329](../adr/0329-gps-ducking-wylacznik-cel-rondo.md) |
| Lokalny cel GPS | Po powrocie do tego samego regionu GPS może ponownie wyznaczyć trasę od nowej pozycji do zapisanej pinezki. Pinezka zapisuje się po udanym wyznaczeniu trasy. Poprawny cel między regionami ma pierwszeństwo podczas startu. | `PlayerPrefs` `nav.dest.<region>`. [NavigationService.PlanToPin, SaveDestination i TryLoadDestination](../../game/Assets/_Project/UI/Navigation/NavigationService.cs) |
| Zwykły cel GPS między regionami | Przy jeździe ze streamingiem GPS wybiera kolejno cel z `-route_to`, zapisany wybór albo domyślny cel streamera. Zapisany wybór „brak” wyłącza trasę między regionami. Odcinki i postęp są wyznaczane od nowego miejsca startu. | `PlayerPrefs` `nav.trip` zawiera ID celu albo `-`. [NavigationService.StartTrip i EndTrip](../../game/Assets/_Project/UI/Navigation/NavigationService.cs), [NavStreamFollower.ChooseTrip](../../game/Assets/_Project/Gameplay/NavStreamFollower.cs) |
| Region i pozycja ciężarówki | Menu podpowiada ostatni region, w którym uruchomiono jazdę z menu. Po rozpoczęciu jazdy ciężarówka pojawia się w punkcie startowym sceny lub w miejscu wyznaczonym przez żądanie startu (np. `-route_s`) i kontrolę wolnego miejsca. | `PlayerPrefs` `menu.region` zapisuje wybór menu przez [BootMenu.StartRegion](../../game/Assets/_Project/UI/BootMenu.cs). Brak zapisu pozycji. [DrivingLabBootstrap.ResolveRouteStart](../../game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs) |
| Aktywny przewóz | Po restarcie trzeba ponownie wybrać dostępną ofertę. Razem z przewozem przepada jego postęp. | Brak zapisu aktywnego przewozu. [NavStreamFollower.StartTrip](../../game/Assets/_Project/Gameplay/NavStreamFollower.cs) uruchamia go z `remember: false`, a [NavigationService.StartTrip](../../game/Assets/_Project/UI/Navigation/NavigationService.cs) trzyma go w pamięci. |
| Liczniki kabiny | Licznik całkowity wraca do wartości początkowej ciężarówki. Dystans jazdy, zużycie od startu i czas jazdy zaczynają się od zera. Poziomy paliwa i płynu SCR wracają do wartości początkowych sesji. | Brak zapisu liczników. [CabScreens](../../game/Assets/_Project/UI/CabDisplays/CabScreens.cs) tworzy nowy [CabDisplaySource](../../game/Assets/_Project/UI/CabDisplays/CabDisplaySource.cs), który nalicza wartości podczas jazdy. |

Ostatni region w menu oraz zapisane cele GPS pomagają zacząć nową jazdę. Docelowy format zapisu pozycji opisuje [architektura gry, §2](../10_ARCHITEKTURA_I_DLC.md#2-zasady-architektury).

#### Anulowanie celu GPS

Tabela B-222 opisuje start na tym samym profilu Windows, w tym samym regionie, bez `-route_to`. Zakłada wcześniej zapisany cel i użycie przycisku **Wyczyść** albo **Wyczyść trasę** na pełnej mapie. Zwykłe zamknięcie obejmuje automatyczny zapis preferencji przy wyjściu z gry. Przy wymuszonym zakończeniu bez późniejszego zapisu wynik na dysku pozostaje `UNVERIFIED` w playerze Win64.

| Aktywny cel | Co robi przycisk | Po zwykłym zamknięciu | Gdy proces zostanie przerwany przed zapisem danej zmiany |
|---|---|---|---|
| Lokalna pinezka | `ClearRoute` usuwa drogę i pinezkę, po czym wywołuje `DeleteKey` dla `nav.dest.<region>`. Udane planowanie wcześniej zapisało współrzędne przez `SaveDestination` i `Save`. | `nav.dest.<region>` jest usunięty. `nav.trip` zachowuje poprzednią wartość, więc streaming nadal może uruchomić zapamiętaną albo domyślną trasę. | Jeżeli usunięcie nie zostało utrwalone, `TryLoadDestination` może odczytać stare `x;y`. Lokalna pinezka może wrócić, jeśli przy starcie nie ruszy trasa międzykaflowa. |
| Zwykła trasa międzykaflowa | `ClearRoute` najpierw wywołuje `EndTrip(true)`. Ta metoda ustawia `nav.trip` na `-` i wywołuje `Save`. Dopiero potem `ClearRoute` wywołuje `DeleteKey` dla `nav.dest.<region>`. | `ChooseTrip` odczytuje `-` i pomija automatyczny start trasy międzykaflowej. `nav.dest.<region>` jest usunięty. | Jeśli przerwanie nastąpi przed utrwaleniem `nav.trip=-`, może wrócić poprzednie ID. Po ukończeniu tego zapisu `ChooseTrip` odczyta `-`, lecz starsza pinezka bieżącego regionu może wrócić, jeśli jej usunięcie nie zostało utrwalone. |

Każde późniejsze `PlayerPrefs.Save()` może utrwalić usunięcie lokalnego klucza. Czyszczenie dotyczy tylko klucza bieżącego regionu, więc wcześniej zapisana pinezka innego regionu może wrócić przy starcie w tamtym regionie. `-route_to` ma pierwszeństwo przed `nav.trip`, także przed `-`. Wybranie braku celu w selektorze tras wywołuje samo `EndTrip(true)`, więc omija usunięcie lokalnego klucza. Ścisła trasa przewozu zachowuje wcześniejszy wybór zwykłej trasy przez warunek `!m_Trip.Strict`.

Źródła zachowania przycisku, zapisu i odczytu. [Pełna mapa i selektor](../../game/Assets/_Project/UI/Navigation/FullMapView.cs#L291) · [ClearRoute, SaveDestination i TryLoadDestination](../../game/Assets/_Project/UI/Navigation/NavigationService.cs#L432) · [EndTrip](../../game/Assets/_Project/UI/Navigation/NavigationService.cs#L515) · [AutoStartTrip](../../game/Assets/_Project/Gameplay/NavStreamFollower.cs#L129) · [ChooseTrip](../../game/Assets/_Project/Gameplay/NavStreamFollower.cs#L236) · [ADR 0302](../adr/0302-gps-trasa-przez-wiele-kafli.md#wybór-celu) · [Unity 6.3 DeleteKey](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/playerprefs/deletekey) · [Unity 6.3 Save](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/playerprefs/save).

---

## 6. Jak zgłosić błąd

W repo nie ma ustalonego kanału zgłoszeń — **zgłoszenie wysyłasz do właściciela** (tak, jak dostałeś grę).

Dołącz:
1. Archiwum ZIP z `Zbierz-logi.cmd` (uruchom **zaraz po** problemie, przed kolejnym startem gry). Po użyciu `-logFile` dołącz też wskazany plik (§5). Jeśli logu sesji brakuje, zaznacz to w zgłoszeniu.
2. **Region** (nazwa z menu albo argument `-scene`) i mniej więcej **gdzie** (ulica, rondo, km trasy).
3. **Godzinę** zdarzenia (żeby znaleźć miejsce w logu).
4. **Jakość grafiki**, limit klatek, tryb ekranu i sposób uruchomienia. Zapisz nazwę użytego pliku startowego oraz informację, czy podano `-stream 1` lub `-force-d3d12` (także przez `Kamion-*-d3d12.cmd`).
5. Używane urządzenie: klawiatura, pad lub kierownica. W przypadku pada i kierownicy podaj model.
6. Opis: co robiłeś → co się stało → czego się spodziewałeś. Czy powtarza się?
7. Zrzut ekranu (klawisz Print Screen / Win+Shift+S) albo krótkie nagranie.

Nie dołączaj danych osobowych. Przed wysłaniem możesz otworzyć archiwum ZIP i sprawdzić zawartość.

---

## Rozbieżności między dokumentacją a kodem

Przegląd s23 (2026-11-16, gałąź `docs-fixes-s23`): w dokumentach wymagających aktualizacji dodano sekcję „Uzupełnienie s23
(zgodność z kodem)”; kodu gry (`game/**`) nie zmieniano.

| # | Rozbieżność | Stan |
|---|---|---|
| 1 | ADR 0261 §6 / „Otwarte”: klawiatura `KeyboardDriverInput`, „mapowanie nie jest konfigurowalne” | **naprawione** w ADR 0261 (uzupełnienie): `PcInputBridge` wstawia `KeyboardBindingsDriverInput` + `GamepadDriverInput`, przypisania do zmiany (ADR 0264) |
| 2 | ADR 0261 nie wymienia Tab (kamera) ani L (lusterka) | **naprawione** w ADR 0261 (uzupełnienie) |
| 3 | ADR 0261 §3: tylko `Kamion-okno.cmd` i `Kamion-knyszyn.cmd` | **naprawione** w ADR 0261 (uzupełnienie: trzy launchery) |
| 4 | `package-windows.py` pakował `Kamion-knyszyn-w.cmd` także bez regionu knyszyn-w w buildzie | **naprawione** w `scripts/package-windows.py` (launcher `-scene` tylko dla sceny/regionu w buildzie), testy `tests/dist`, ADR 0271 i docs/12 (uzupełnienie) |
| 5 | ADR 0270 §4: „auto = High jak ADR 0261” (to samo w ADR 0261 §5) | **naprawione** w ADR 0270 i ADR 0261 (uzupełnienie: dobór sprzętowy ADR 0269, progi, nigdy Ultra) |
| 6 | HANDOVER 16.11 00:0x: „`Kamion-knyszyn.cmd` startuje knyszyn-w” | **zostaje** — to wpis historyczny w dzienniku lidera, poprawiony już wpisem HANDOVER 16.11 04:0x; skrypt startuje `knyszyn` |
| 7 | `dist/windows/README.txt.in`: niepełna lista klawiszy, pad 3 akcje | **naprawione**: pełna lista klawiszy i pada wg `DrivingActionCatalog` + gdzie zmienić przypisania |
| 8 | ADR 0263: FFB bez wyjścia, brak kreatora kalibracji i panelu kierownicy | **naprawione** w ADR 0263 (uzupełnienie opisuje stan: `NullForceFeedbackSink`, brak UI, ustawienia tylko w PlayerPrefs `controls.wheel`); sama funkcja **zostaje do zrobienia** (natywny sink FFB, UI — `game/**`) |
| 9 | Menu startowe: „brak w tym APK” / „Region niedostępny w tym APK” także na PC | **zostaje** — tekst w kodzie gry (`GameBootstrap.cs:232`, `BootMenu.cs:121`), poza zakresem zmian dokumentacji |
| 10 | D70 (270°/900°) a kod: dotykowa 180–900°, USB 270–900° (domyślnie 540°) | **naprawione** w ADR 0263 (uzupełnienie rozdziela oba zakresy); D70 (decyzja właściciela) bez zmian — nie podaje minimum, 180° to wartość z kodu |

Przegląd P19 (16.11 wieczór, gałąź `player-guide-r2`, tylko ta instrukcja):

| # | Rozbieżność | Stan |
|---|---|---|
| 11 | ADR 0261, uzupełnienie s23 §3: „trzy launchery, `build-windows.ps1:94-96`” | **zostaje** w ADR (dopisek ADR 0276 w tym samym pliku mówi już o `Kamion-<region>.cmd`); stan kodu: launchery pisze `postbuild-windows.py` — `Kamion-okno.cmd`, `Kamion-<region>.cmd` dla każdego regionu w buildzie, `Kamion-korytarz.cmd` |
| 12 | `build-windows.ps1` (nagłówek i komentarz przy postbuild): „launchers (windowed)” | **zostaje** — `Kamion-korytarz.cmd` jest pełnoekranowy; tylko komentarz |
| 13 | `collect-logs.ps1` / `Zbierz-logi.cmd` nie zbiera `%LOCALAPPDATA%\CrashDumps` (tam był dump crasha D3D12 16.11) | **poprawione** (build-hygiene-s23): `collect-logs.ps1` zbiera `Kamion*.dmp` (2 najnowsze, ≤ 1 GB), README w zipie o tym mówi |
| 14 | `dist/windows/README.txt.in` (README w zip): brak `Kamion-korytarz.cmd`, `Kamion-<region>.cmd`, `-force-d3d11`, `CrashDumps` | **poprawione** (build-hygiene-s23): README opisuje korytarz, skróty regionów, `Kamion-d3d11.cmd` / `Kamion-korytarz-d3d11.cmd`, CrashDumps; od ADR 0291 (18.11) D3D11 jest domyślne, launchery to `Kamion-d3d12.cmd` / `Kamion-korytarz-d3d12.cmd` |
| 15 | HANDOVER 16.11 15:2x: skróty dla gracza pełny ekran bez ramki, `resizableWindow` + Alt+Enter | **częściowo** — pełny ekran ma tylko `Kamion-korytarz.cmd`; `Kamion-okno.cmd` / `Kamion-<region>.cmd` nadal 1600 × 900, `resizableWindow: 0` |
| 16 | ADR 0261 „Otwarte”: „Dotykowy HUD jest widoczny także na PC” | **nieaktualne** w ADR — kod (ADR 0265) ukrywa go na PC przy „auto”; widoczny tylko przy zapisanym „zawsze” |
| 17 | Wcześniejsza wersja tej instrukcji: „argumentu `-stream` w `origin/main` nie ma” | **naprawione** — streaming scalony 16.11 (`int-stream-s23`), opis w sekcji 1.4 |

## UNVERIFIED (do sprawdzenia przez właściciela/testera)

- Wszystkie przypisania osi i przycisków kierownic w `wheel_profiles.json` (żadnego profilu nie sprawdzono na sprzęcie).
- Wpływ pedału sprzęgła na jazdę.
- Który przycisk myszy obraca widok (przeciąganie) i jak dokładnie otworzyć pełną mapę z minimapy.
- Że `settings_pc.json`, `input_bindings.json` i `diag\` leżą w tym samym folderze co `Player.log` (wynika z
  dokumentacji Unity i ze skryptu `collect-logs.ps1`, nie z pomiaru).
- Działanie pada w gotowej grze (ADR 0261: „Pad: UNVERIFIED”).
- Procedurę zbierania logów sprawdzono w Windows PowerShell 5.1 na danych syntetycznych (B-228). Odbiór na faktycznej sesji playera #12 pozostaje do wykonania.
- Alt+Enter w gotowej grze (`allowFullscreenSwitch: 1`) i czy zmiana trybu skrótem zapisuje się w `settings_pc.json`.
- Czy D3D11 (domyślne od ADR 0291) zapobiega awarii `887a0001`. Na D3D11 dotąd jej nie odnotowano. Na D3D12 wystąpiła raz i nie udało się jej powtórzyć.
- Przejazd między `knyszyn` i `knyszyn-w` oraz między `knyszyn-w` i `dw671-tykocin-01`, gdzie trasy autopilota się nie łączą. Pomiar obejmował tylko odcinek `knyszynska` → `dk65-03`.
- Które regiony mają sceny `_Tile` w danym wydaniu (zależy od lokalnego importu, poza gitem).
- Czy na komputerach testerów powstają zrzuty w `%LOCALAPPDATA%\CrashDumps` (WER `LocalDumps` domyślnie wyłączone).

<!-- źródła (ścieżka:linia | fragment, który musi być w tej linii; origin/main):
scripts/build-windows.ps1:87 | $name = "kamion-$version-$sha
scripts/build-windows.ps1:134 | $exePath.sha256
game/ProjectSettings/ProjectSettings.asset:15 | companyName: woogitsugames
game/ProjectSettings/ProjectSettings.asset:16 | productName: Kamion
game/ProjectSettings/ProjectSettings.asset:114 | fullscreenMode: 1
scripts/package-windows.py:9 | -win64.zip
scripts/package-windows.py:520 | artifacts/dist
scripts/package-windows.py:75 | "build.json", "Kamion.exe.sha256"
scripts/package-windows.py:71 | *_DoNotShip
scripts/package-windows.py:73 | *.pdb
scripts/package-windows.py:507 | Zbierz-logi.cmd
dist/windows/README.txt.in:9 | Rozpakuj cały folder
dist/windows/README.txt.in:11 | SmartScreen
dist/windows/README.txt.in:13 | Uruchom mimo to
game/Assets/_Project/Platform/PlatformServices.cs:35 | string flag = "-" + key;
game/Assets/_Project/Platform/PlatformServices.cs:36 | args.Length - 1
game/Assets/_Project/Gameplay/GameBootstrap.cs:178 | GetLaunchArgument("scene")
game/Assets/_Project/Gameplay/GameBootstrap.cs:179 | LaunchSceneFor(scene)
game/Assets/_Project/Gameplay/GameBootstrap.cs:217 | RegionScenes.UsesHighContent(QualityTiers.Current)
game/Assets/_Project/Gameplay/RegionCatalog.cs:113 | a.alias
game/Assets/_Project/Gameplay/RegionCatalog.cs:114 | CityPrefix + t
game/Assets/_Project/Gameplay/Resources/Regions/region_catalog.json:155 | "alias": "c"
game/Assets/_Project/Gameplay/GameBootstrap.cs:65 | GetLaunchArgument("tier")
game/Assets/_Project/Gameplay/GameBootstrap.cs:68 | QualityTiers.SavedTier
game/Assets/_Project/Gameplay/GameBootstrap.cs:74 | PcGraphicsTiers.DefaultFor(hw, out string why)
game/Assets/_Project/Rendering/Runtime/QualityTiers.cs:36 | StringComparison.OrdinalIgnoreCase
game/Assets/_Project/Rendering/Runtime/QualityTiers.cs:13 | "Low", "Medium", "High", "Ultra"
game/Assets/_Project/Gameplay/GameBootstrap.cs:105 | GetLaunchArgument("fps")
game/Assets/_Project/Gameplay/GameBootstrap.cs:39 | DesktopTargetFps = 60
game/Assets/_Project/Gameplay/GameBootstrap.cs:108 | QualityTiers.SavedFrameRate
game/Assets/_Project/UI/Settings/PcSettingsRuntime.cs:59 | !fpsFromArgument
game/Assets/_Project/UI/Settings/PcSettingsRuntime.cs:61 | !tierFromArgument
game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs:379 | GetLaunchArgument("route_s")
game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs:380 | GetLaunchArgument("route_end")
game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs:408 | [START] start moved along the route
game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs:209 | GetLaunchArgument("trailer")
game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs:296 | case "solo"
game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs:297 | case "pusta"
game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs:298 | case "24t"
game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs:299 | case "40t"
game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs:38 | DefaultSpawn = LabSpawn.Cargo24t
game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs:216 | m_Spawn = LabSpawn.Empty
game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs:248 | GetLaunchArgument("lighting")
game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs:246 | clear | overcast | lowsun | dusk
game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs:249 | lighting = menuLighting
game/Assets/_Project/Core/Settings/DisplayModes.cs:153 | StartsWith("-screen-"
game/Assets/_Project/UI/Settings/PcSettingsRuntime.cs:57 | StartupDisplayPolicy.ShouldApply
game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs:208 | GetLaunchArgument("autopilot")
game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs:72 | StraightRunMode = "straight080"
game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs:564 | mode == "circle25"
game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs:185 | AUTOPILOT (pomiar)
game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs:228 | GetLaunchArgument("speed")
game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs:360 | s > 0 ? s : 50f
game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs:525 | s > 0 ? s : 80f
game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs:568 | (r25 ? 25f : 40f)
game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs:212 | LabSpawn.Gross40t
game/Assets/_Project/Gameplay/DesktopAutoShot.cs:29 | arg("shot")
game/Assets/_Project/Gameplay/DesktopAutoShot.cs:30 | arg("quit_t")
game/Assets/_Project/Gameplay/DesktopAutoShot.cs:36 | arg("shot_t"), 20f
game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs:258 | GetLaunchArgument("telemetry") == "1"
game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs:179 | GetLaunchArgument("devhud") == "1"
game/Assets/_Project/Gameplay/GameBootstrap.cs:93 | GetLaunchArgument("camlog") == "1"
game/Assets/_Project/Rendering/Runtime/PcGraphicsTiers.cs:42 | "-pc_tiers"
game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs:167 | GetLaunchArgument("engine_audio")
game/Assets/_Project/Gameplay/PcInputBridge.cs:60 | new GamepadDriverInput(Actions.Gamepad
game/Assets/_Project/Gameplay/PcInputBridge.cs:61 | new KeyboardBindingsDriverInput(Actions.Keyboard
game/Assets/_Project/Gameplay/PcInputBridge.cs:65 | Bootstrap.Keyboard.Enabled = false
game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs:131 | m_Mixer.Add(PcWheel.Input)
game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs:772 | m_Mixer.MenuOpen
game/Assets/_Project/Input/DrivingActionCatalog.cs:68 | "<Keyboard>/w", "<Keyboard>/upArrow"
game/Assets/_Project/Input/DrivingActionCatalog.cs:68 | <Gamepad>/rightTrigger
game/Assets/_Project/Input/DrivingActionCatalog.cs:69 | "<Keyboard>/s", "<Keyboard>/downArrow"
game/Assets/_Project/Input/DrivingActionCatalog.cs:69 | <Gamepad>/leftTrigger
game/Assets/_Project/Input/DrivingActionCatalog.cs:50 | "<Keyboard>/a", "<Keyboard>/d"
game/Assets/_Project/Input/DrivingActionCatalog.cs:51 | "<Keyboard>/leftArrow", "<Keyboard>/rightArrow"
game/Assets/_Project/Input/DrivingActionCatalog.cs:67 | <Gamepad>/leftStick/x
game/Assets/_Project/Input/DrivingActionCatalog.cs:77 | <Keyboard>/space
game/Assets/_Project/Input/DrivingActionCatalog.cs:77 | <Gamepad>/buttonSouth
game/Assets/_Project/Input/DrivingActionCatalog.cs:73 | <Keyboard>/1
game/Assets/_Project/Input/DrivingActionCatalog.cs:73 | <Gamepad>/buttonWest
game/Assets/_Project/Input/DrivingActionCatalog.cs:74 | <Keyboard>/2
game/Assets/_Project/Input/DrivingActionCatalog.cs:74 | <Gamepad>/buttonEast
game/Assets/_Project/Input/DrivingActionCatalog.cs:75 | <Keyboard>/3
game/Assets/_Project/Input/DrivingActionCatalog.cs:75 | <Gamepad>/select
game/Assets/_Project/Input/DrivingActionCatalog.cs:71 | <Keyboard>/e
game/Assets/_Project/Input/DrivingActionCatalog.cs:71 | <Gamepad>/rightShoulder
game/Assets/_Project/Input/DrivingActionCatalog.cs:72 | <Keyboard>/q
game/Assets/_Project/Input/DrivingActionCatalog.cs:72 | <Gamepad>/leftShoulder
game/Assets/_Project/Input/DrivingActionCatalog.cs:76 | <Keyboard>/m
game/Assets/_Project/Input/DrivingActionCatalog.cs:78 | <Keyboard>/x
game/Assets/_Project/Input/DrivingActionCatalog.cs:78 | <Gamepad>/dpad/down
game/Assets/_Project/Input/DrivingActionCatalog.cs:79 | <Keyboard>/z
game/Assets/_Project/Input/DrivingActionCatalog.cs:79 | <Gamepad>/leftStickPress
game/Assets/_Project/Input/DrivingActionCatalog.cs:92 | <Keyboard>/b
game/Assets/_Project/Input/DrivingActionCatalog.cs:83 | <Keyboard>/comma
game/Assets/_Project/Input/DrivingActionCatalog.cs:83 | <Gamepad>/dpad/left
game/Assets/_Project/Input/DrivingActionCatalog.cs:84 | <Keyboard>/period
game/Assets/_Project/Input/DrivingActionCatalog.cs:84 | <Gamepad>/dpad/right
game/Assets/_Project/Input/DrivingActionCatalog.cs:85 | <Keyboard>/h
game/Assets/_Project/Input/DrivingActionCatalog.cs:85 | <Gamepad>/dpad/up
game/Assets/_Project/Input/DrivingActionCatalog.cs:86 | <Keyboard>/k, <Gamepad>/rightStickPress
game/Assets/_Project/UI/Driving/DrivingHud.Desktop.cs:135 | HornButtonWidget
game/Assets/_Project/Input/DrivingActionCatalog.cs:87 | Tryb wycieraczek, <Keyboard>/u, None
game/Assets/_Project/Input/DrivingActionCatalog.cs:93 | <Keyboard>/t
game/Assets/_Project/Input/DrivingActionCatalog.cs:94 | <Keyboard>/g
game/Assets/_Project/Input/DrivingActionCatalog.cs:88 | "<Keyboard>/c", "<Keyboard>/tab"
game/Assets/_Project/Input/DrivingActionCatalog.cs:88 | <Gamepad>/buttonNorth
game/Assets/_Project/Input/DrivingActionCatalog.cs:95 | <Gamepad>/rightStick
game/Assets/_Project/Input/DrivingActionCatalog.cs:89 | <Keyboard>/l
game/Assets/_Project/Input/DrivingActionCatalog.cs:91 | <Keyboard>/v
game/Assets/_Project/Input/DrivingActionCatalog.cs:157 | if (d.Visible) Binding(sb, ref first, prefix + index, "", ""
game/Assets/_Project/Camera/CameraRig.cs:5 | Cab = 0, Chase = 1, Orbit = 2
game/Assets/_Project/Gameplay/PcInputBridge.cs:79 | m_Rig.NextMode()
game/Assets/_Project/Input/GamepadDriverInput.cs:64 | a.Look.ReadValue<Vector2>()
game/Assets/_Project/UI/Driving/DrivingHud.cs:216 | AddLookDelta
game/Assets/_Project/UI/Driving/DrivingHud.cs:217 | AddZoom
game/Assets/_Project/UI/Driving/TouchWidgets.cs:165 | drag = look around / orbit, scroll = zoom
game/Assets/_Project/Gameplay/NavigationInstaller.cs:36 | mini.OnOpenMap = full.Open
game/Assets/_Project/UI/Navigation/FullMapView.cs:697 | e.scrollDelta.y
game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs:821 | m_Selector == GearSelector.Reverse
game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs:785 | kb.escapeKey.wasPressedThisFrame
game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs:785 | pad.startButton.wasPressedThisFrame
game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs:787 | FullMapView.HandleBack()
game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs:788 | ReturnToMenu()
game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs:837 | Keyboard.Enabled && kb != null && kb.kKey.isPressed
game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs:792 | kb.cKey.wasPressedThisFrame
game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs:184 | OpenMenu = ReturnToMenu
game/Assets/_Project/UI/Layout/UiFocus.cs:14 | arrows / Enter / Esc, pad stick / d-pad / A / B
game/Assets/_Project/UI/Layout/UiFocus.cs:186 | k.tabKey.wasPressedThisFrame
game/Assets/_Project/UI/Layout/UiFocus.cs:58 | HUD button: pointer only
game/Assets/_Project/UI/Settings/PcSettingsPanel.cs:156 | escapeKey.wasPressedThisFrame
game/Assets/_Project/UI/Settings/PcSettingsPanel.cs:157 | Gamepad.current.buttonEast.wasPressedThisFrame
game/Assets/_Project/UI/AboutPanel.cs:136 | g.rightStick.ReadValue().y
game/Assets/_Project/UI/AboutPanel.cs:140 | k.upArrowKey.isPressed
game/Assets/_Project/UI/AboutPanel.cs:141 | k.pageUpKey.isPressed
game/Assets/_Project/UI/Settings/PcSettingsTexts.cs:63 | Przypisania klawiszy i pada…
game/Assets/_Project/UI/Settings/PcSettingsPanel.cs:389 | OpenBindings
game/Assets/_Project/UI/Settings/PcSettingsTexts.cs:70 | Dolne szkła (klasa IV)
game/Assets/_Project/Input/Display/HudPreferences.cs:49 | MirrorWide = true
game/Assets/_Project/Gameplay/PcInputBridge.cs:67 | ControlSettingsPanel.OpenInputBindings = OpenBindings
game/Assets/_Project/UI/InputBindingsPanel.cs:219 | "Klawiatura"
game/Assets/_Project/UI/InputBindingsPanel.cs:221 | "Pad"
game/Assets/_Project/UI/InputBindingsPanel.cs:290 | "—" dla pustego przypisania
game/Assets/_Project/Input/DrivingActions.cs:165 | WithControlsExcluding("<Keyboard>/escape")
game/Assets/_Project/Input/DrivingActions.cs:166 | "<Gamepad>/start" : "<Keyboard>/backspace"
game/Assets/_Project/Input/DrivingActions.cs:167 | WithTimeout(10f)
game/Assets/_Project/Input/DrivingActions.cs:149 | return a.name
game/Assets/_Project/UI/InputBindingsPanel.cs:210 | Przywróć domyślne
game/Assets/_Project/UI/InputBindingsPanel.cs:152 | Martwa strefa gałki
game/Assets/_Project/UI/InputBindingsPanel.cs:154 | Krzywa gałki (1 = liniowa)
game/Assets/_Project/UI/InputBindingsPanel.cs:156 | Skręt przy prędkości
game/Assets/_Project/UI/InputBindingsPanel.cs:162 | Szybkość skrętu
game/Assets/_Project/Input/InputBindingsStore.cs:53 | input_bindings.json
game/Assets/_Project/Input/Resources/Controls/wheel_profiles.json:28 | "id": "lg-g29"
game/Assets/_Project/Input/Resources/Controls/wheel_profiles.json:57 | "id": "lg-g920"
game/Assets/_Project/Input/Resources/Controls/wheel_profiles.json:80 | "id": "lg-g923"
game/Assets/_Project/Input/Resources/Controls/wheel_profiles.json:103 | "id": "tm-t300"
game/Assets/_Project/Input/Resources/Controls/wheel_profiles.json:126 | "id": "tm-t150"
game/Assets/_Project/Input/Resources/Controls/wheel_profiles.json:149 | "id": "ft-csl"
game/Assets/_Project/Input/Resources/Controls/wheel_profiles.json:30 | UNVERIFIED-MAPPING
game/Assets/_Project/Input/Resources/Controls/wheel_profiles.json:35 | "defaultRangeDeg": 540
game/Assets/_Project/Input/Resources/Controls/wheel_profiles.json:36 | "control": "stick/x"
game/Assets/_Project/Input/Resources/Controls/wheel_profiles.json:37 | "throttle": { "control": "stick/y"
game/Assets/_Project/Input/Resources/Controls/wheel_profiles.json:38 | "brake":    { "control": "rz"
game/Assets/_Project/Input/Resources/Controls/wheel_profiles.json:39 | "clutch":   { "control": "slider"
game/Assets/_Project/Input/Resources/Controls/wheel_profiles.json:42 | "button13", "button14", "button15", "button16", "button17", "button18"
game/Assets/_Project/Input/Resources/Controls/wheel_profiles.json:43 | "shifterReverse": "button19"
game/Assets/_Project/Input/Resources/Controls/wheel_profiles.json:45 | "paddleUp": "button5"
game/Assets/_Project/Input/Resources/Controls/wheel_profiles.json:46 | "paddleDown": "button6"
game/Assets/_Project/Input/Resources/Controls/wheel_profiles.json:48 | "RangeToggle", "control": "button7"
game/Assets/_Project/Input/Resources/Controls/wheel_profiles.json:49 | "ParkingBrake", "control": "button1"
game/Assets/_Project/Input/Resources/Controls/wheel_profiles.json:50 | "RetarderMore", "control": "button2"
game/Assets/_Project/Input/Resources/Controls/wheel_profiles.json:51 | "RetarderLess", "control": "button3"
game/Assets/_Project/Input/Resources/Controls/wheel_profiles.json:52 | "Hazard", "control": "button4"
game/Assets/_Project/Input/HidWheelDriverInput.cs:121 | intent.ShiftDelta += 1
game/Assets/_Project/Input/HidWheelDriverInput.cs:122 | intent.ShiftDelta -= 1
game/Assets/_Project/Input/HidWheelDriverInput.cs:105 | intent.DirectSteer = true
game/Assets/_Project/Input/HidWheelDriverInput.cs:98 | first reading = centre
game/Assets/_Project/Input/HidWheelDriverInput.cs:118 | intent.Clutch = Pedal(m_Clutch
game/Assets/_Project/Input/WheelSteeringMap.cs:22 | RangeMinDeg = 270f, RangeMaxDeg = 900f
game/Assets/_Project/Input/WheelSettings.cs:14 | PrefKey = "controls.wheel"
game/Assets/_Project/Input/PcWheel.cs:15 | NullForceFeedbackSink.Instance
game/Assets/_Project/Input/ForceFeedback.cs:24 | public bool Available => false;
game/Assets/_Project/Input/HShifterMapper.cs:22 | GatesPerRange = 6
game/Assets/_Project/Input/HShifterMapper.cs:26 | NeutralHoldS = 0.6f
game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs:806 | if (intent.ShiftDelta > 0) input.ShiftUp = true;
game/Assets/_Project/Input/ControlSettings.cs:43 | public float wheelRangeDeg = TouchHalfRangeComfortDeg;
game/Assets/_Project/Input/ControlSettings.cs:29 | TouchHalfRangeComfortDeg = 270f
game/Assets/_Project/Input/ControlSettings.cs:23 | RangeMin = 180f, RangeMax = 900f
game/Assets/_Project/UI/ControlSettingsPanel.cs:190 | Step(Settings.wheelRangeDeg, d, 90f
game/Assets/_Project/UI/BootMenu.cs:290 | PcSettingsTexts.MenuButton
game/Assets/_Project/UI/Settings/PcSettingsTexts.cs:10 | Ekran, grafika, dźwięk
game/Assets/_Project/UI/Settings/PcSettingsTexts.cs:38 | Zastosuj
game/Assets/_Project/UI/Settings/PcSettingsTexts.cs:40 | Zachować nowy tryb ekranu?
game/Assets/_Project/Core/Settings/DisplayModes.cs:105 | DefaultSeconds = 15f
game/Assets/_Project/UI/Settings/PcSettingsPanel.cs:243 | T.Resolution
game/Assets/_Project/Core/Settings/PcSettingsData.cs:64 | UsesNativeResolution => width <= 0
game/Assets/_Project/UI/Settings/PcSettingsTexts.cs:20 | "okno", "bez ramki", "pełny ekran"
game/Assets/_Project/Core/Settings/PcSettingsData.cs:61 | mode = WindowModes.Borderless
game/Assets/_Project/Core/Settings/PcSettingsData.cs:108 | public bool vsync;
game/Assets/_Project/Core/Settings/PcSettingsData.cs:192 | the menu greys it out
game/Assets/_Project/Core/Settings/PcSettingsData.cs:99 | FpsCaps = { 30, 60, 75, 120, 144, 0 }
game/Assets/_Project/Core/Settings/PcSettingsData.cs:100 | DefaultFpsCap = 60
game/Assets/_Project/UI/Settings/PcSettingsTexts.cs:27 | "auto", "niska", "średnia", "wysoka", "ultra"
game/Assets/_Project/Core/Settings/PcSettingsData.cs:110 | graphicsTier = TierChoices.Auto
game/Assets/_Project/UI/Settings/PcSettingsPanel.cs:366 | T.TierLabels[0] + " ("
game/Assets/_Project/Core/Settings/PcSettingsData.cs:103 | HudScaleMin = 0.8f, HudScaleMax = 1.4f, HudScaleStep = 0.1f
game/Assets/_Project/Core/Settings/PcSettingsData.cs:111 | hudScale = 1f
game/Assets/_Project/UI/Settings/PcSettingsPanel.cs:262 | T.UnitsMetric
game/Assets/_Project/Core/Settings/PcSettingsData.cs:104 | VolumeStep = 0.05f
game/Assets/_Project/Core/Settings/PcSettingsData.cs:78 | master = 1f
game/Assets/_Project/UI/Settings/PcSettingsTexts.cs:31 | Głośność ogólna
game/Assets/_Project/UI/Settings/PcSettingsTexts.cs:34 | Sygnały kabiny
game/Assets/_Project/Core/Settings/PcSettingsStore.cs:132 | settings_pc.json
game/Assets/_Project/UI/BootMenu.cs:270 | Pora dnia (trasy)
game/Assets/_Project/UI/StartMenuOptions.cs:18 | "Pochmurno", "Niskie słońce", "Zmierzch"
game/Assets/_Project/UI/BootMenu.cs:272 | Jakość grafiki
game/Assets/_Project/UI/BootMenu.cs:276 | Limit klatek
game/Assets/_Project/Rendering/Runtime/QualityTiers.cs:14 | SupportedFrameRates = { 30, 60 }
game/Assets/_Project/UI/StartMenuOptions.cs:43 | persist: true
game/Assets/_Project/UI/ControlSettingsPanel.cs:283 | Zmiany działają od razu i zapisują się same.
game/Assets/_Project/UI/ControlSettingsPanel.cs:227 | Czułość rozglądania
game/Assets/_Project/UI/ControlSettingsPanel.cs:228 | Pole widzenia
game/Assets/_Project/Input/ControlSettings.cs:36 | FovMin = 45f, FovMax = 75f
game/Assets/_Project/UI/ControlSettingsPanel.cs:231 | Ruch głowy
game/Assets/_Project/UI/ControlSettingsPanel.cs:236 | "synteza", "ElevenLabs"
docs/11_DECYZJE_WLASCICIELA.md:125 | Intel Core i5-6400 / AMD Ryzen 3 1200, NVIDIA GTX 660 / AMD RX 460 / Intel HD 630 (2 GB VRAM), 8 GB RAM
docs/11_DECYZJE_WLASCICIELA.md:125 | Cel: tier Low, 1080p, **30 fps**
docs/11_DECYZJE_WLASCICIELA.md:126 | Intel Core i5-9600 / AMD Ryzen 5 3600, NVIDIA GTX 1660 / AMD RX 590, 12 GB RAM
docs/11_DECYZJE_WLASCICIELA.md:126 | Cel: tier High, 1080p, **60 fps**
docs/11_DECYZJE_WLASCICIELA.md:127 | ≤ 25 GB
docs/11_DECYZJE_WLASCICIELA.md:124 | Windows 10 64-bit
game/Assets/_Project/Rendering/Runtime/PcTierTable.cs:156 | IsSoftware(hw.gpuName)
game/Assets/_Project/Rendering/Runtime/PcTierTable.cs:157 | IsIntegrated(hw.gpuName)
game/Assets/_Project/Rendering/Runtime/PcTierTable.cs:121 | LowBelowRamMb = 7000
game/Assets/_Project/Rendering/Runtime/PcTierTable.cs:123 | UnknownVramTier = PcTier.Medium
game/Assets/_Project/Rendering/Runtime/PcTierTable.cs:115 | LowBelowVramMb = 3500
game/Assets/_Project/Rendering/Runtime/PcTierTable.cs:117 | MediumBelowVramMb = 5500
game/Assets/_Project/Rendering/Runtime/PcTierTable.cs:119 | HighMinRamMb = 11000
game/Assets/_Project/Rendering/Runtime/PcTierTable.cs:125 | AutoCeiling = PcTier.High
HANDOVER.md:243 | Low 535 / Medium 379 / High 334 / Ultra 194 fps
scripts/collect-logs.ps1:42 | AppData\LocalLow\$Company\$Product
scripts/collect-logs.ps1:25 | $Company = 'woogitsugames'
scripts/collect-logs.ps1:26 | $Product = 'Kamion'
scripts/collect-logs.ps1:59 | 'Player.log', 'Player-prev.log'
scripts/collect-logs.ps1:60 | 'diag'
scripts/collect-logs.ps1:43 | $Company\$Product\Crashes
scripts/collect-logs.ps1:28 | $MaxCrashes = 5
scripts/collect-logs.ps1:12 | system.txt
scripts/collect-logs.ps1:14 | <user> / <pc>
scripts/collect-logs.ps1:15 | nothing is uploaded anywhere
scripts/collect-logs.ps1:30 | [switch]$DxDiag
scripts/collect-logs.ps1:37 | GetFolderPath('Desktop')
game/Assets/_Project/Telemetry/DiagnosticsSampler.cs:185 | Path.Combine(Application.persistentDataPath, "diag")
game/Assets/_Project/Telemetry/DiagnosticsSampler.cs:187 | frametimes.csv
game/Assets/_Project/Telemetry/DiagnosticsSampler.cs:189 | summary.json
game/Assets/_Project/Gameplay/GameBootstrap.cs:97 | campose.csv
docs/adr/0261-build-windows.md:99 | nie jest konfigurowalne
docs/adr/0261-build-windows.md:22 | Kamion-okno.cmd` i `Kamion-knyszyn.cmd`
docs/adr/0271-dystrybucja-pc.md:16 | deweloperski `Kamion-knyszyn.cmd`
docs/adr/0270-menu-ustawien-pc.md:27 | auto = High jak ADR 0261
docs/adr/0261-build-windows.md:72 | Pad: UNVERIFIED
HANDOVER.md:236 | `Kamion-knyszyn.cmd` startuje knyszyn-w
game/Assets/_Project/UI/BootMenu.cs:121 | Region niedostępny w tym APK
game/Assets/_Project/Gameplay/GameBootstrap.cs:232 | brak w tym APK
scripts/postbuild-windows.py:47 | WINDOW_ARGS = "-screen-fullscreen 0 -screen-width 1600 -screen-height 900"
scripts/postbuild-windows.py:48 | WINDOW_LAUNCHER = "Kamion-okno.cmd"
scripts/postbuild-windows.py:166 | return f"Kamion-{region_id}.cmd"
scripts/postbuild-windows.py:178 | launcher_text(f"-scene {rid}")
scripts/postbuild-windows.py:162 | {WINDOW_ARGS}{tail} %*
scripts/postbuild-windows.py:26 | the build (read from the "[BUILD] Windows x64 -> ... scenes=[...]" line of the build log
scripts/postbuild-windows.py:52 | CORRIDOR_LAUNCHER = "Kamion-korytarz.cmd"
scripts/postbuild-windows.py:53 | CORRIDOR_NEEDS = ("knyszyn", "knyszyn-s")
scripts/postbuild-windows.py:180 | if all(r in regions for r in CORRIDOR_NEEDS):
scripts/postbuild-windows.py:54 | -screen-fullscreen 1 -window-mode borderless -scene knyszyn -stream 1 %*
scripts/postbuild-windows.py:44 | BUILD_ID = "build-id.json"
scripts/postbuild-windows.py:21 | "<ver> (<sha>) · dane <contentHash>" in the menu, the "Informacje" screen
scripts/build-windows.ps1:137 | $RepoRoot/scripts/postbuild-windows.py
scripts/build-windows.ps1:13 | launchers (windowed; the project default is fullscreen)
scripts/build-windows.ps1:136 | # (Kamion-okno.cmd + Kamion-<region>.cmd; ProjectSettings default is fullscreen, not changed here, ADR 0261).
scripts/package-windows.py:78 | (int-h3-s23: no developer-only exception any more; Kamion-knyszyn.cmd starts the knyszyn region for testers)
scripts/package-windows.py:266 | is in the build; Kamion-okno.cmd and other launchers without -scene always ship.
scripts/package-windows.py:79 | LAUNCHER_SCENE_RE = re.compile(
scripts/package-windows.py:509 | Bez zrzutow: Zbierz-logi.cmd -NoCrashes
game/Assets/_Project/Gameplay/GameBootstrap.cs:172 | Both are one-shot per process (int-h3-s23
game/Assets/_Project/Gameplay/GameBootstrap.cs:182 | [BOOT] launch argument scene already used this run: staying in the menu
game/Assets/_Project/UI/BootMenu.cs:184 | REGION — START NA POCZĄTKU TRASY
game/Assets/_Project/UI/BootMenu.cs:121 | RegionStartLabel = "Jedź w wybranym regionie"
game/Assets/_Project/Gameplay/DrivingLabBootstrap.cs:241 | platform.GetLaunchArgument("stream")
game/Assets/_Project/World/Runtime/Streaming/WorldStreamer.cs:221 | public static bool IsRequested(string streamArgument) => EnabledOverride ?? streamArgument == "1";
game/Assets/_Project/World/Runtime/Streaming/WorldStreamer.cs:206 | if (!IsRequested(streamArgument)) return null;
game/Assets/_Project/World/Runtime/Streaming/WorldStreamer.cs:157 | [STREAM] off: region {start.regionId} not in the tile graph
game/Assets/_Project/World/Runtime/Streaming/WorldStreamer.cs:169 | [STREAM] off: no neighbour tile scene of
game/Assets/_Project/World/Runtime/Streaming/WorldStreamer.cs:180 | Debug.Log($"[STREAM] on: start {start.regionId}
game/Assets/_Project/World/Runtime/Streaming/WorldStreamer.cs:208 | EndsWith("_High", System.StringComparison.Ordinal) ? RegionScenes.HighTier : RegionScenes.LowTier
game/Assets/_Project/World/Runtime/Streaming/WorldStreamer.cs:209 | StreamingSettings.BudgetForTier(Game.Rendering.QualityTiers.Current, !Application.isMobilePlatform);
game/Assets/_Project/World/Runtime/Streaming/WorldStreamer.cs:481 | Not in this APK: stay Unloaded; the seam stays closed
game/Assets/_Project/World/Runtime/Streaming/WorldStreamer.cs:26 | then the tile is Ready and the seam with each Ready neighbour opens
game/Assets/_Project/World/Runtime/Streaming/WorldStreamer.cs:81 | public float routeJoinM = 3f;
game/Assets/_Project/World/Runtime/Streaming/TileSceneSource.cs:48 | public bool IsAvailable(string region, string tier) => m_InBuild(RegionScenes.TileScenePathFor(region, tier));
game/Assets/_Project/World/Runtime/RegionScenes.cs:26 | "World_dk65-04_Tile", "WorldC_Tile", "World_knyszyn_High_Tile"
game/Assets/_Project/World/Runtime/Streaming/StreamingPolicy.cs:40 | public float maxSpeedMs = 25f;
game/Assets/_Project/World/Runtime/Streaming/StreamingPolicy.cs:42 | public float loadTimeS = 8f;
game/Assets/_Project/World/Runtime/Streaming/StreamingPolicy.cs:44 | public float activationTimeS = 1f;
game/Assets/_Project/World/Runtime/Streaming/StreamingPolicy.cs:46 | public float cookTimeS = 1f;
game/Assets/_Project/World/Runtime/Streaming/StreamingPolicy.cs:48 | public float marginM = 150f;
game/Assets/_Project/World/Runtime/Streaming/StreamingPolicy.cs:55 | public int maxTiles = 4;
game/Assets/_Project/World/Runtime/Streaming/StreamingPolicy.cs:71 | BaseLoadRadiusM => maxSpeedMs * (loadTimeS + activationTimeS + cookTimeS) + marginM
game/Assets/_Project/World/Runtime/Streaming/StreamingPolicy.cs:99 | case "Low": return 640f;
game/Assets/_Project/World/Runtime/Streaming/StreamingPolicy.cs:100 | case "Medium": return 800f;
game/Assets/_Project/World/Runtime/Streaming/StreamingPolicy.cs:101 | case "High": return 1450f;
game/Assets/_Project/World/Runtime/Streaming/StreamingPolicy.cs:102 | case "Ultra": return 2000f;
game/Assets/_Project/Editor/Build/RegionBuildList.cs:121 | ADR 0235: the streamed tile scene goes with its region when it was imported (older imports: none).
game/Assets/_Project/World/Import/WorldSceneBuilder.cs:222 | [IMPORT] tile scene {tilePath}
game/Assets/_Project/World/Runtime/Streaming/Resources/WorldStreaming/tile_graph.json:782 | "id": "bialystok-industrial-c..knyszyn",
game/Assets/_Project/World/Runtime/Streaming/Resources/WorldStreaming/tile_graph.json:804 | "id": "knyszyn-w..dk65-monki-01",
game/Assets/_Project/Gameplay/Resources/Regions/region_catalog.json:161 | "name": "d67",
game/Assets/_Project/Gameplay/Resources/Regions/region_catalog.json:183 | "name": "d67-full"
tools/worldgen/streaming/tile_graph.py:14 | A portal is a route exit of tile A that is the route entry of tile B on their shared edge
Data/Regions/knyszyn/route_endpoints.json:3 | -> roundabout DK65/DW671 -> DW671 Tykocka -> Rynek.
Data/Regions/knyszyn-w/route_endpoints.json:3 | DK65 Obozowa north-westbound from the east tile edge (seam with knyszyn
Data/Regions/dk65-monki-01/route_endpoints.json:3 | next lattice tile (-10,9) not built
Data/Regions/dw671-tykocin-01/route_endpoints.json:3 | from the north tile edge (seam with knyszyn-w
Data/Regions/dw671-tykocin-01/route_endpoints.json:3 | next lattice tile (-9,6) not built
game/Assets/_Project/Gameplay/WorldSafetyNet.cs:35 | Koniec mapy za ok. 250 m: droga zamknięta, zwolnij
HANDOVER.md:272 | 18 pierścienia: dk65-monki-02..07, monki, monki-e, dw671-tykocin-02..09, tykocin
HANDOVER.md:311 | **int-stream-s23: GATE PASS** (run2: knyszynska→dk65-01→02→03, 4 kafle, 0 zamkniętych szwów
HANDOVER.md:312 | **SCALONE int-stream-s23** (`b2fb6303c`)
game/ProjectSettings/ProjectSettings.asset:87 | defaultIsNativeResolution: 1
game/ProjectSettings/ProjectSettings.asset:102 | resizableWindow: 0
game/ProjectSettings/ProjectSettings.asset:113 | allowFullscreenSwitch: 1
game/ProjectSettings/ProjectSettings.asset:538 | m_BuildTargetGraphicsAPIs:
game/ProjectSettings/ProjectSettings.asset:539 | m_BuildTarget: iOSSupport
game/ProjectSettings/ProjectSettings.asset:542 | m_BuildTarget: AndroidPlayer
game/Assets/_Project/Core/Settings/DisplayModes.cs:153 | a == "-window-mode" || a == "-popupwindow"
HANDOVER.md:299 | Właściciel: okno gry nie da się powiększyć
HANDOVER.md:300 | `d3d12: Device failed error (887a0001)`
HANDOVER.md:300 | Doraźnie: lider uruchomił z `-force-d3d11`
HANDOVER.md:300 | `%LOCALAPPDATA%\CrashDumps\Kamion.exe.73136.dmp`
game/Assets/_Project/Input/Display/TouchControlsPolicy.cs:10 | Auto = 0,
game/Assets/_Project/Input/Display/TouchControlsPolicy.cs:35 | default: return handheldBuild || (touchscreenPresent && touchSeen);
game/Assets/_Project/Input/Display/TouchControlsPolicy.cs:33 | case TouchControlsMode.Always: return true;
game/Assets/_Project/Input/Display/TouchControlsPolicy.cs:34 | case TouchControlsMode.Never: return false;
game/Assets/_Project/Input/Display/TouchControlsPolicy.cs:76 | "zawsze" : m == TouchControlsMode.Never ? "nigdy" : "auto"
game/Assets/_Project/Input/Display/TouchControlsPolicy.cs:86 | PrefTouchControls = "ui.touchControls"
game/Assets/_Project/Input/Display/TouchControlsPolicy.cs:102 | PlayerPrefs.GetInt(PrefTouchControls, 0)
game/Assets/_Project/Input/Display/TouchControlsPolicy.cs:118 | PlayerPrefs.SetInt(PrefTouchControls, (int)v);
game/Assets/_Project/UI/Layout/UiViewport.cs:109 | bool desktop = m_DesktopOverride ?? !TouchControlsPolicy.Current;
game/Assets/_Project/UI/ControlSettingsPanel.cs:201 | "KONTROLKI DOTYKOWE I EKRAN"
game/Assets/_Project/UI/ControlSettingsPanel.cs:202 | Segment3(content, left, ref y, "Pokazuj"
game/Assets/_Project/UI/ControlSettingsPanel.cs:204 | "Skala HUD (monitor)"
game/Assets/_Project/UI/ControlSettingsPanel.cs:186 | "KIEROWNICA DOTYKOWA"
game/Assets/_Project/UI/ControlSettingsPanel.cs:214 | "GYRO (PRZECHYŁ TELEFONU)"
HANDOVER.md:302 | kontrolki dotykowe na PC = zapisane ustawienie właściciela `ui.touchControls=1` (nie bug)
scripts/collect-logs.ps1:43 | $crashDir = Join-Path $env:TEMP "$Company\$Product\Crashes"
scripts/collect-logs.ps1:29 | [switch]$NoCrashes,
scripts/collect-logs.ps1:15 | Crash dumps (*.dmp) are binary and are NOT
docs/adr/0261-build-windows.md:107 | `Kamion-knyszyn-w.cmd` (`-scene knyszyn-w`) — `scripts/build-windows.ps1:94-96`
docs/adr/0261-build-windows.md:88 | skróty `Kamion-<region>.cmd` powstają dla każdego regionu w buildzie
docs/adr/0261-build-windows.md:98 | Dotykowy HUD (kierownica, pedały ekranowe) jest widoczny także na PC
dist/windows/README.txt.in:10 | Kamion.exe (pełny ekran) albo Kamion-okno.cmd (okno 1600 x 900)
dist/windows/README.txt.in:43 | Raporty awarii: %TMP%\woogitsugames\Kamion\Crashes
-->

<!-- dokumentacja zewnętrzna (sprawdzona 16.11.2026):
Unity 6000.0, Player command line arguments (-force-d3d11, -force-d3d12, -screen-fullscreen, -window-mode exclusive|borderless, -popupwindow, -logFile):
  https://docs.unity.com/en-us/engine/6000.0/manual/unity-editor/command-line-arguments/player
Unity 6000.0, PlayerSettings.allowFullscreenSwitch: "Enable to allow users to switch between full-screen and windowed mode using OS-specific keyboard shortcuts."
  https://docs.unity.com/en-us/engine/6000.0/script-reference/unityeditor/playersettings/allowfullscreenswitch
Microsoft Learn, Collecting User-Mode Dumps (WER LocalDumps): "This feature is not enabled by default."; DumpFolder default %LOCALAPPDATA%\CrashDumps
  https://learn.microsoft.com/en-us/windows/win32/wer/collecting-user-mode-dumps
-->
