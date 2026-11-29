# Odbiór wizualny kabiny i zestawu TRAKT przed #11

**FAIL dla odbioru przed #11.** Otwarty jest rozjazd świeżego prefabu i zapisanej sceny, nieczytelny styk naczepy z podłożem w overcast oraz nocna widoczność w lusterkach.

## Warunki odbioru

- Gałąź **codex-cab-critic-s25**. Baza `a9f7937658e3cfb343dc8b75972732d3682242cf`, zgodna z lokalnym main w chwili rozpoczęcia. Unity 6000.3.28f1, DrivingLab, Win64, `URP_PC_High`, 1920 × 1080, MSAA 4×, skala renderu 1,0.
- Kryteria `docs/06_GRAFIKA_ANTI_AI_SLOP.md` §2, §4, §5 i §7 oraz ADR 0294, 0340, 0341, 0355. Porównanie referencyjne do wcześniejszych renderów projektu w `docs/reports/visual/truck-A7/` zestawiono w [referencji A7](../../../../artifacts/codex-cab-critic-s25/reference-a7.jpg). Pełne dopasowanie do współczesnej fotografii z fotela kierowcy jest `UNVERIFIED`.
- `before/` zawiera pierwszy przebieg ze świeżym ciągnikiem i starszą kopią naczepy. `after/` pokazuje stan zapisanej sceny po wygenerowaniu obu prefabów. `coupled/` odtwarza deklarowany przez generator start sprzęgniętego zestawu. Ustawienie pozy i przywrócenie rodzica kamer działa wyłącznie w pamięci podczas QA. Kod jest w [authored_overrides.cs.txt](../../../../artifacts/codex-cab-critic-s25/authored_overrides.cs.txt).
- Presety nocne oceniono w nieoświetlonej części placu. Ujęcia obejmują ustawienia domyślne i wymuszone światła mijania. Deszcz odtworzono przez wymuszenie mokrej warstwy `rq_wet=1` i statyczne próbki fazy 0, 0,25, 0,50, 0,75. Dynamiczna jazda, cofanie oraz przejścia LOD pozostają `UNVERIFIED`.

## Bramka wg obszarów

| Obszar | Wynik | Obserwacja |
|---|---|---|
| Dzienny widok z kabiny, HUD | **PASS** | Obręcz kadruje zestaw wskaźników przy 70°. Przy 55° dolna część deski wypada z pola widzenia. Przy 75° wchodzą kolejne fragmenty słupka i górny frit szyby. Pasek prędkości HUD pojawia się w pościgu, a w kabinie prędkość widać na zegarach. |
| Lusterka w dzień, szkła klasy IV | **PASS statyczny** | W obu powiększeniach klasa IV daje szerszy widok asfaltu i linii blisko boku pojazdu. W okienkach głównych widać wąski bok zestawu i tło. Runner raportuje po dwie kamery i dwie tekstury IV. [Lewe](../../../../artifacts/codex-cab-critic-s25/crops/left-physical-iv.jpg) · [Prawe](../../../../artifacts/codex-cab-critic-s25/crops/right-physical-iv.jpg) |
| Szyba i wycieraczki | **PASS statyczny** | W czterech fazach oba pióra zmieniają położenie. Przy nawrocie widać dwa sektory z mniejszą ilością filmu i kropli. W zwykłym kadrze ślad pozostaje subtelny, a linie placu są czytelne. [Nawrót](../../../../artifacts/codex-cab-critic-s25/crops/wiper-turn.jpg) · [Maska](../../../../artifacts/codex-cab-critic-s25/crops/wiper-mask.jpg) |
| Przycisk klaksonu | **PASS wizualny** | Etykieta czytelna w kabinie i w pościgu. Sposób zakomunikowania klikalności opisano w P3. |
| Trzy osie widoku zewnętrznego | **PASS po ustawieniu pozy QA** | Przód ¾ `truck-34`, bok pełnego zestawu `lab-combo-side`, tył ¾ `trailer-34`. Każda kamera ma clear i overcast. Dodatkowe ujęcie `lab-combo-34` pokazuje prawą stronę. |
| Materiały i zużycie | **P2** | Lakier, guma, felgi i firanka są odróżnialne, zachowane są fałdy i zapięcia firanki. Wzór zabrudzeń osłon ciągnika wymaga korekty. Zużycie aut ruchu drogowego pozostaje `UNVERIFIED`, bo DrivingLab nie zawiera ich w przeglądanych kadrach. |
| LOD | **PASS dla statycznej geometrii, ruch UNVERIFIED** | W kadrze boku zostały wykazane renderery LOD0 naczepy i renderery LOD0/LOD1 ciągnika. Nie potwierdzono przejść w ruchu ani kosztu GPU. [TSV](../../../../artifacts/codex-cab-critic-s25/coupled/clear/side-renderers.tsv) |
| Cienie kontaktowe | **FAIL** | Ciągnik czytelnie opiera się na asfalcie. Tylne koła naczepy w overcast dają wrażenie oderwania od niego. |
| Lusterka o zmierzchu i w nocy | **FAIL w nocy** | Zmierzch zachowuje orientację na placu. W nocy jasna warstwa brudu przejmuje obraz w obu parach okienek. |

## Usterki

### P1 — Świeży prefab nie odtwarza pozycji zapisanej w DrivingLab

Scena przypisuje pozycję ciągnika staremu identyfikatorowi transformacji. Nowy prefab ma prawidłowy GUID, ale inny identyfikator. Log po otwarciu sceny pokazuje ciągnik w `(0, 0, 0)`, naczepę w `(0, 0, −179,320)` i brak zgodnej serializowanej referencji `DrivingLabBootstrap.vehicle`. Po odtworzeniu pozy z generatora ciągnik stoi na `z = −180,000 m` i widać zestaw. To potwierdza błąd odtwarzalności statycznego QA. Bootstrap ma wyszukiwanie zastępcze w `Awake`, a zachowanie playera pozostaje `UNVERIFIED`. Lider powinien zweryfikować świeżą generację obu prefabów i zapis powiązań sceny przed użyciem jej jako dowodu dla #11. [Wycinek przed/po](../../../../artifacts/codex-cab-critic-s25/crops/spawn-ab.jpg) · [Referencje serializacji](../../../../artifacts/codex-cab-critic-s25/drivinglab-prefab-refs.txt)

### P1 — Brak czytelnego styku opon naczepy z nawierzchnią w overcast

Na zbliżeniu tylnego zespołu trzech osi całe dolne krawędzie opon da się obrysować. Cień przy styku praktycznie znika, a naczepa wizualnie unosi się nad płytą. Słońce daje czytelniejszy cień kierunkowy w clear. Log QA wykazuje kontaktowy caster ciągnika z 25 trafieniami w grunt. Generator naczepy nie dodaje tego komponentu. W prefabie odczytano wysokość pivotów kół 0,5069316 m i promień spłaszczenia 0,515 m z logu generatora. Te wartości opisują statyczne ustawienie, więc sam obraz nie rozstrzyga o prześwicie fizycznym. Geometria prześwitu i zachowanie zawieszenia w playerze pozostają `UNVERIFIED`. Do poprawy jest wizualny styk kół naczepy pod rozproszonym światłem. [Overcast](../../../../artifacts/codex-cab-critic-s25/crops/trailer-contact-overcast.jpg) · [Clear](../../../../artifacts/codex-cab-critic-s25/crops/trailer-contact-clear.jpg)

### P1 — Nocny nalot na okienkach dominuje nad odbiciem

O zmierzchu nadal widać krawędź asfaltu i bok zestawu, ale dolne połowy szkieł mają jasny, nieregularny osad. W nocy kurz i obwódki zaschniętych kropli są wyraźniejsze niż krawędź naczepy i oznakowanie za pojazdem. Wymuszenie świateł mijania zachowuje ten objaw w okienku po prawej. Do oceny cofania potrzebny jest kontrolowany punkt za zestawem w playerze oraz porównanie kontrastu z ograniczoną jasnością filmu. Same kadry nie potwierdzają sprawności lusterek podczas cofania. [Zmierzch](../../../../artifacts/codex-cab-critic-s25/crops/dusk-left.jpg) · [Noc](../../../../artifacts/codex-cab-critic-s25/crops/night-right.jpg) · [Noc, światła mijania](../../../../artifacts/codex-cab-critic-s25/crops/night-low-right.jpg)

### P2 — Jednolity wzór zabrudzeń na bocznych osłonach ciągnika

Szerokie ukośne smugi przechodzą przez środek białej osłony stopni, a powtarzalne pionowe zacieki układają się przy dolnej granicy paneli. Stopnie, guma i metal felgi mają odrębne odpowiedzi na światło. W brudzie osłony brakuje związku ze szczelinami i wyrzutem spod kół. Firanka wypada lepiej dzięki widocznym fałdom, pasom i śladom na progach. [Osłona i koło](../../../../artifacts/codex-cab-critic-s25/crops/tractor-skirt-overcast.jpg)

### P3 — Płaski stan spoczynkowy klaksonu

Etykieta `Klakson` jest czytelna w trzech FOV i w kamerze pościgowej. Ciemny prostokąt umieszczony na tle kierownicy wygląda w spoczynku jak etykieta ekranowa. Subtelna krawędź przycisku ułatwi rozpoznanie akcji. Zachowanie po kliknięciu i dźwięk pozostają `UNVERIFIED`. [Przycisk i zegary](../../../../artifacts/codex-cab-critic-s25/crops/horn.jpg)

## Pomiary i odtworzenie

| Ujęcie overcast | Tris przed → po odtworzeniu pozy | drawsEst przed → po |
|---|---:|---:|
| Kabina 55° HUD | 173 151 → 175 875 | 131 → 212 |
| Kabina 70° HUD | 175 359 → 177 791 | 147 → 236 |
| Kabina 75° HUD | 175 849 → 178 449 | 152 → 247 |
| Przód ¾ | 212 086 → 299 429 | 116 → 111 |
| Bok pełnego zestawu | 90 059 → 234 900 | 52 → 117 |
| Tył ¾ | 210 704 → 301 711 | 188 → 315 |

Wartości z `stats.txt` to estymacje CPU przed SRP batchingiem. Stan przed w tabeli to `after/`, czyli oba świeże prefaby przy pozach zapisanej sceny. Kamera, elementy placu i geometria pojazdów w jej polu widzenia zmieniają się razem z pozycją. [Pełne porównanie](../../../../artifacts/codex-cab-critic-s25/stats-comparison.tsv) · [Pomiary FOV](../../../../artifacts/codex-cab-critic-s25/coupled/clear/cab-audit.tsv)

Generator zgłosił `TRUCK_RESULT: OK` oraz `TRAILER_RESULT: OK`. Raportowane przez Unity trójkąty LOD 0/1/2 to 106 269 / 42 750 / 17 991 dla zewnętrza ciągnika, 2 464 / 1 262 / 366 dla szyb, 101 683 / 41 057 / 19 260 dla wnętrza oraz 88 847 / 24 344 / 7 825 dla naczepy. [Log ciągnika](../../../../artifacts/codex-cab-critic-s25/logs/build-tractor.log) · [Log naczepy](../../../../artifacts/codex-cab-critic-s25/logs-after/build-trailer.log)

Zweryfikowano rozdzielczość i obejrzano **94 PNG** na zestawieniach i wycinkach. Przebiegi `before/` (27), `after/` (32) i `coupled/` (35) mają indeksy SHA-256. [Przed](../../../../artifacts/codex-cab-critic-s25/before-png.tsv) · [Po regeneracji](../../../../artifacts/codex-cab-critic-s25/after-png.tsv) · [Zestaw sprzęgnięty](../../../../artifacts/codex-cab-critic-s25/coupled-png.tsv)

Cztery wymagane testy GIS zwróciły **62 passed**. [Log](../../../../artifacts/codex-cab-critic-s25/logs/gis.txt)

Odtworzenie ujęć sprzęgniętych przy wygenerowanych prefabach z bazy zadania

```powershell
pwsh -File artifacts/codex-cab-critic-s25/run-coupled.ps1
```
