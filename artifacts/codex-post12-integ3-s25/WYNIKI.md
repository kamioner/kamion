# Integracja po buildzie #12 · partia 3

Gałąź `codex-post12-integ3-s25` startowała z `5a5577bb9` (partia 2). Najpierw scalono `main` z `c6d5e5f1e`, następnie 36 gałęzi w podanej kolejności. B-180, B-215, B-217, B-218, B-221, B-224, B-227 i B-230 były już w historii tego `main`. W `main` była też poprawka P2 B-180 z `94f596adf`, która sprawdza kanoniczny PNG grime przy braku wpisu w manifeście. B-195 i B-199 weszły przez swoje gałęzie `fix`, obejmujące źródłowe commity. [Kolejność z hashami i rodzicami](scalenia.txt) · [Przypięte źródła](refs.txt) · [Gałęzie obecne w main](juz-w-main.txt)

## Konflikty

- We wszystkich scaleniach zachowano integracyjny `STATUS.md`. Oba rejestry właściciela, BACKLOG-S21 i ODBIOR-12, po końcowym uzgodnieniu mają dokładną treść z przypiętego `main`. Propozycje statusów z gałęzi źródłowych są do przeniesienia przez lidera. [Rejestr konfliktów](konflikty.txt)
- HUD używa domyślnej flagi lustra w teście sanizacji. B-156 używa tego samego źródła dostępności kafli dla listy i uruchomienia oferty oraz zachowuje kontrolę pozy i sprzęgnięcia. W NavRunner jedna kompilacja `TileGraph` i dołączony formater nazw B-193. Atrapa `Color` sterowania pozostaje zapisywalna dla istniejących prób.
- B-192 pobiera ścieżkę Start i treść monitu z katalogu, a B-189fix zachowuje Backspace, obsługę odłączenia pada i sprzątanie nasłuchu. Importy Input System w teście wspólnym nadal mają osłonę kompilacji Unity.
- Preflight zachowuje normalizację SHA grafu B-194, sprawdzenie ID B-197 przed odczytami, oba zestawy prób selekcji i metadanych B-198 oraz osobne cache B-199fix na granicy etapów. CI zachowuje selekcję zmian i osobny job `worldgen-tests`.
- B-227/B-229 łączą identyfikację pakietu i logów z filtrowaniem załączników. Obie rodziny testów uruchamiają dostarczany skrypt. B-241/B-243 zachowują normalizację pary prędkości i surowy kierunek OSM używany przy doborze `turn:lanes`. ADR 0150 zawiera także reguły nazw ulic. B-250 zachowuje oba znaczniki początku próbkowania, UTC i QPC. ADR 0266 opisuje ciągłość okna B-224 i zgodność z podsumowaniem B-249.

## Testy offline

Zakończono dystrybucję Windows **147/147** (partia 2: 131/131) i cztery bramki budżetowe GIS **77/77** (partia 2: 77/77). Pozostałe przebiegi w toku. [Dystrybucja](dist.log) · [Bramki](gis-budzet.log)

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

Przebudowy i importu kafli, Unity, playera Windows, telefonu i pakowania produkcyjnego #12 nie wykonywano. Zmiany pozostają w gałęzi integracyjnej. Lider po publikacji #12 wykonuje [odbiór Unity i odświeżenie kafli](ODBIOR.md).

| Pozycja | Proponowany status | Kryterium odbioru lidera |
| --- | --- | --- |
| Integracja po #12, partia 3 | Scalona na gałęzi roboczej, odbiór Win64 otwarty | Odczytać logi offline, wykonać kontrole Unity i High w obu pogodach, odświeżyć tylko wskazany zakres, przenieść pozycje z raportów źródłowych do rejestrów właściciela. |
| B-195 / B-199 | Poprawki P2 po recenzji włączone | Zweryfikować wejścia finalnego #12 i oddzielnie przeprowadzić migrację stempli fal. |
| B-234 / B-239 / B-240 / B-241 / B-243 | Kod i nadpisania scalone, produkt `UNVERIFIED` | Odświeżyć potwierdzone kafle, sprawdzić oznakowanie, GPS i kadry. |
