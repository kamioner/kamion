# Integracja po buildzie #12 · partia 3

Gałąź `codex-post12-integ3-s25` startowała z `5a5577bb9` (partia 2). Najpierw scalono `main` z `c6d5e5f1e`, następnie 36 gałęzi w podanej kolejności. B-180, B-215, B-217, B-218, B-221, B-224, B-227 i B-230 były już w historii tego `main`. W `main` była też poprawka P2 B-180 z `94f596adf`, która sprawdza kanoniczny PNG grime przy braku wpisu w manifeście. B-195 i B-199 weszły przez swoje gałęzie `fix`, obejmujące źródłowe commity. [Kolejność z hashami i rodzicami](scalenia.txt) · [Przypięte źródła](refs.txt) · [Gałęzie obecne w main](juz-w-main.txt) · [Kontrola historii](kontrola-historii.txt)

## Konflikty

- We wszystkich scaleniach zachowano integracyjny `STATUS.md`. Oba rejestry właściciela, BACKLOG-S21 i ODBIOR-12, po końcowym uzgodnieniu mają dokładną treść z przypiętego `main`. Propozycje statusów z gałęzi źródłowych są do przeniesienia przez lidera. [Rejestr konfliktów](konflikty.txt)
- HUD używa domyślnej flagi lustra w teście sanizacji. B-156 używa tego samego źródła dostępności kafli dla listy i uruchomienia oferty oraz zachowuje kontrolę pozy i sprzęgnięcia. W NavRunner jedna kompilacja `TileGraph` i dołączony formater nazw B-193. Atrapa `Color` sterowania pozostaje zapisywalna dla istniejących prób.
- B-192 pobiera ścieżkę Start i treść monitu z katalogu, a B-189fix zachowuje Backspace, obsługę odłączenia pada i sprzątanie nasłuchu. Importy Input System w teście wspólnym nadal mają osłonę kompilacji Unity.
- Preflight zachowuje normalizację SHA grafu B-194, sprawdzenie ID B-197 przed odczytami, oba zestawy prób selekcji i metadanych B-198 oraz osobne cache B-199fix na granicy etapów. CI zachowuje selekcję zmian i osobny job `worldgen-tests`.
- B-227/B-229 łączą identyfikację pakietu i logów z filtrowaniem załączników. Obie rodziny testów uruchamiają dostarczany skrypt. B-241/B-243 zachowują normalizację pary prędkości i surowy kierunek OSM używany przy doborze `turn:lanes`. ADR 0150 zawiera także reguły nazw ulic. B-250 zachowuje oba znaczniki początku próbkowania, UTC i QPC. ADR 0266 opisuje ciągłość okna B-224 i zgodność z podsumowaniem B-249.

## Testy offline

| Próba | Partia 2 | Partia 3 |
| --- | ---: | ---: |
| Cztery bramki budżetowe GIS | 77/77 | **77/77** |
| Dystrybucja Windows | 131/131 | **147/147** |
| PhysicsRunner | 375/375 | **406/406** |
| NavRunner | 182/182 | **209/209** |
| ControlsRunner | 16/16 | **26/26** |
| HUD | 15/15 | **20/20** |
| Recorder .NET | 12/12 | **13/13** |
| GPU A/B pytest | 22/22 | **22/22** |
| Wydajność PC pytest | — | **106/106** |
| Blender, walidator kabiny | — | **9/9** |

[Dystrybucja](dist.log) · [Bramki](gis-budzet.log) · [Fizyka](physics-runner.log) · [Nawigacja](nav-runner-po.log) · [Sterowanie](controls-runner-po.log) · [Recorder](recorder-runner.log) · [PC](pcperf.log) · [Blender](blender-kabina.log)

- GIS z partii 2: 166 zaliczeń i 1 pominięcie. Próby zmian partii 3: 481 zaliczeń i 1 znane niepowodzenie `test_terrain_fallback_supplies_only_missing_nodes`. Test oczekuje metadanych NMT bez `margin_samples`, które zwraca dotychczasowy generator. Worldgen i B-186 37/37, doctor offline 6/6. [GIS z partii 2](gis-zmiany.log) · [GIS z partii 3](gis-partia3.log) · [Worldgen](worldgen-offline.log)
- About 30/30, Loop 30/30, Settings 33/33, Spawn 53/53, PC Settings 4/4, streaming 6/6, LampCheck 190/190, rebinding 9/9, monity 2/2 i culling bez błędów. Plan B-092, plan GPU A/B i próby skryptów telefonu zakończone. Blender 4.2.16 odtworzył B-141, maksymalny błąd końcówki w próbie 64,86 → 13,04 mm lewa i 14,65 → 6,06 mm prawa. [Rebinding](rebinding.log) · [Wycieraczki Blender](blender-b141.log) · [Pomiary CSV](b141-sweep.csv) · [Kody wyjścia](exit-codes.txt)
- Pierwsze próby sterowania i nawigacji ujawniły brak odczytu złożonego JSON w atrapie i brak `CargoPreset` w projekcie testowym. Po przywróceniu tych elementów oba runnery przechodzą.

- Audio po dołączeniu lokalnych zależności z cache **119/119**. Początkowa kolekcja zatrzymała się na brakujących modułach. Powtórka B-177 odtwarza 0/96 rozbieżności postoju i masek lustra po zmianie. Zaliczono także test izolowanej atrapy worktree i próbę czasu cyklu wycieraczek. [Audio](audio-koncowe.log) · [Lusterka](b177-mirrors.log) · [CSV przed](b177-przed.csv) · [CSV po](b177-po.csv) · [Worktree](test-agent-worktree.log)

### Pełny przebieg GIS

| Wynik | Partia 1 | Partia 2 | Partia 3 |
| --- | ---: | ---: | ---: |
| Zaliczono | 4242 | 4267 | **4346** |
| Niepowodzenia | 18 | 15 | **15** |
| Pominięto / xfail / wyłączono | 6 / 1 / 12 | 6 / 1 / 12 | **6 / 1 / 12** |
| Czas | 1:23:36 | 1:21:48 | **1:29:20** |

- Wszystkie 15 identyfikatorów jest wspólnych z obiema poprzednimi partiami. **0 nowych niepowodzeń** względem listy 18 znanych przypadków. Kod wyjścia pytest wynosi 1. Trzy przekroczenia budżetu miejskiego mają te same wartości co poprzednio: Starosielce Low 1 588 805 / 1 550 000, `dw671-jezewo-02` High 2 102 182 / 2 000 000, `dw678-01` High 2 112 856 / 2 000 000. Testy połączeń nadal zgłaszają 0,12 m różnicy długości i 2,452 m różnicy rzędnych na szwie. [Log pełny](gis.log) · [Porównanie po identyfikatorach](porownanie-gis.json)
- Zakres jak w partii 2. Wyłączono `test_build_twice_same_hashes` i 11 przypadków `test_world_roads.py` zależnych od fixtury uruchamiającej generator. Pytest ponownie zapisał CRLF w metadanych iglaków JRG nr 2. Przywrócono LF i sprawdzono identyczność bajtów z HEAD. PhysicsRunner zgłosił znane z partii 2 ostrzeżenie xUnit1031. [Powtórzenie prób](testy.ps1) · [Kontrola końców linii](skutek-uboczny-gis.txt)

## Liczby i PNG przed i po

- B-195fix w syntetycznej próbie autora po podmianie ZIP uzyskał rdzeń/pierścień `new/old → new/new` i 2 → 1 ścieżek GPKG. B-199fix po zapisie paczki tej samej długości ze starym mtime uzyskał 3 → 0 opublikowanych indeksów. Dla zgodnych danych zachował 3/3 SHA indeksów kosztem 5 → 6 otwarć. [B-195fix](../codex-b195fix-s25/WYNIKI.md) · [B-199fix](../codex-b199fix-s25/WYNIKI.md)
- B-234 w planie dodaje 5 drzew przy boisku. Na obu parach Blendera widać korony nad ogrodzeniem i istniejącą drogę dojazdową. B-240 odnotował 3 → 0 słupków za wjazdem na odtworzonej geometrii pięciu kafli. B-241 wykazał 11 zmienionych krawędzi KRTG w czterech kaflach. B-243 na syntetycznym wlocie odwróconym daje 0 → 6 glifów P-8, w dwóch rzędach, w kolejności GPS `05/04/10`. [B-234](../codex-b234-s25/WYNIKI.md) · [B-240](../codex-b240-s25/WYNIKI.md) · [B-241](../codex-b241-s25/WYNIKI.md) · [B-243](../codex-b243-s25/WYNIKI.md)

![B-234, Blender clear, przed po lewej i po po prawej](b234-blender-clear.png)

![B-234, Blender overcast, przed po lewej i po po prawej](b234-blender-overcast.png)

![B-240, syntetyczny schemat słupków przed i po](b240-skrajnia.png)

![B-243, syntetyczny rzut siatki P-8 przed i po](b243-p8.png)

Obejrzano archiwalne pary Starosielce ze zmianami pobocza i skarpy. Pochodzą z wcześniejszego odbioru Unity High. Odbiór wizualny scalonej partii pozostaje `UNVERIFIED`. [Pochodzenie kadrów](../codex-review-held4-s25/WYNIKI.md)

![Archiwum Starosielce, Unity High clear, przed i po](archiwum-starosielce-clear.png)

![Archiwum Starosielce, Unity High overcast, przed i po](archiwum-starosielce-overcast.png)

## Przekazanie

Zmiany obejmują generator świata, nawigację, wejście, telemetrykę PC, dystrybucję, testy, plany fal i dane autorskie. [Lista plików względem partii 2](zmienione-pliki.txt) · [Kontrola ścieżek chronionych](chronione-sciezki.txt)

Przy zapisie dowodów zbyt szeroki wzorzec Git chwilowo objął lokalne PNG poza katalogiem zadania. Zastąpiłem własny commit zapisem z jawną listą plików. Kontrola historii partii 3 potwierdza brak tego commita na gałęzi i puste różnice ścieżek chronionych. Pliki źródłowe PNG pozostały na dysku.

Przebudowy i importu kafli, Unity, playera Windows, telefonu i pakowania produkcyjnego #12 nie wykonywano. Zmiany pozostają w gałęzi integracyjnej. Lider po publikacji #12 wykonuje [odbiór Unity i odświeżenie kafli](ODBIOR.md).

| Pozycja | Proponowany status | Kryterium odbioru lidera |
| --- | --- | --- |
| Integracja po #12, partia 3 | Scalona na gałęzi roboczej, odbiór Win64 otwarty | Odczytać logi offline, wykonać kontrole Unity i High w obu pogodach, odświeżyć tylko wskazany zakres, przenieść pozycje z raportów źródłowych do rejestrów właściciela. |
| B-195 / B-199 | Poprawki P2 po recenzji włączone | Zweryfikować wejścia finalnego #12 i oddzielnie przeprowadzić migrację stempli fal. |
| B-234 / B-239 / B-240 / B-241 / B-243 | Kod i nadpisania scalone, produkt `UNVERIFIED` | Odświeżyć potwierdzone kafle, sprawdzić oznakowanie, GPS i kadry. |
