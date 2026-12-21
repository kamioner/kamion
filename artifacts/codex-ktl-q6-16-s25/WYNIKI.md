# Q6-16 · częściowo · bez akceptacji wydania

Gałąź codex-ktl-q6-16-s25, baza cfa4b22bf0, kod 879d98a9f1. Lab Win64 Unity 6000.3.28f1, GTX 1070, D3D11, High 1280×720, import High z materialTier Medium. Slot heavy zwolniony. Bez zmian zwykłego playera. Brakuje integracji Q5-20 (7860f4eb8d), zgłoszono liderowi. Lab tymczasowo stosuje odczyt UV z Q5-20 i kamery zapisane do 0,01 m. Nie odtwarza całej migawki 4036 kafli. SHA-256 czterech plików z archiwum zgodne z candidate-manifest Q5-03. Kafle izolowane, szare tło poza granicą.

## Wynik z drogi

Wiersze 080-080, 082-085, 087-063, 109-078. Lewa kolumna clear, prawa overcast. [Przed](before-road.jpg) i [po](final-road.jpg), dodatkowe [przed](before-near.jpg) i [po](final-near.jpg), [zbliżenie przed](before-zoom.jpg) i [po](final-zoom.jpg). Obejrzano też widoki z góry. Pełne PNG i logi w before, after (iteracja pośrednia), final. 26/26 wpisów cameras.txt zgodnych przed i po. Pierwszą próbę z czarnymi zdjęciami powtórzono w widocznym oknie. Lab sprawdza liczbę kolorów.

- 080-080 i 082-085 mają piętra, ościeża, szprosy i ciemny cokół. Wciąż jednolite materiały i brak zagospodarowania przy wejściach. Klin asfaltu 080-080 poza zakresem.
- 087-063 dwa sąsiednie domy miały moduł 3. W drugiej iteracji niezależne bity identyfikatora dobierają wykończenie i zmieniają bryłę. Widać różne połacie i elewacje. Bryły nadal uproszczone.
- 109-078 NIE. Historyczny cel około 527 m od kamery, las na linii widoku. Dodatkowy kadr near z wierzchołka drogi do okna około 334 m, mała sylwetka na horyzoncie. W zoom 8° WORKING_VALUE widać dom mieszkalny przy północnej granicy. To diagnostyka, nie zaliczenie widoku kierowcy. Położenia BDOT bez przesuwania. Potrzebna kontrola dróg dojazdowych i sąsiedniego kafla.

## Pomiary

|Kafel|Domy / gospodarcze|Trójkąty przed → po|Fabryka ms przed → po|
|---|---|---|---|
|109-078|8 / 22|2430 → 6201|476,894 → 620,173|
|082-085|14 / 31|4028 → 12667|296,693 → 406,381|
|087-063|8 / 18|2071 → 5166|285,708 → 311,954|
|080-080|10 / 19|2558 → 7698|400,602 → 437,792|

audit.txt liczy rekordy bez kontekstu. Suma trójkątów 11087 → 31732 z VILLAGE w player.log, osiem siatek na kafel, vertexCount/3 przy rozpakowanych indeksach KtlSurfaces. builds.csv to pojedyncze synchroniczne wywołania całego kafla. Bez izolacji obciążenia i pomiaru jazdy. Wzrost kosztu wymaga profilowania i LOD przed odbiorem. GIS cztery zestawy 77/77 w budgets.txt. EditMode KtlFactoryTests.Village 2/2 w final/EditMode.xml. Bez PlayMode, niezależnej recenzji i walidacji wszystkich kolizji.

Village.cs korzysta z 12 modułów VillageModules.cs bez zmiany biblioteki źródłowej. KtlSurfaces.cs przekazuje pochodzenie wysokości. BuildingJobs.cs realizuje wnęki i cokół. KtlFactoryTests.cs sprawdza spadek, wejścia i piętra. Wymiary i dobór materiałów WORKING_VALUE. Pozostałe pliki to STATUS.md, audit.py, lab.ps1, road.txt, near.txt i ten raport. Przywrócono śledzone skutki Unity, zostawiono 26 nieśledzonych .meta.

## Odtworzenie na tej gałęzi przed integracją Q5-20

    uv run --project tools/worldgen --with lz4 python artifacts/codex-ktl-q6-16-s25/audit.py
    pwsh artifacts/codex-ktl-q6-16-s25/lab.ps1 retest 0

Po integracji lider powinien uzgodnić fragment kamer w KtlReview z lab.ps1, sprawdzić profilowanie i powtórzyć High w obu pogodach. Bez scalenia i push.
