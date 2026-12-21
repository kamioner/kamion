# codex-ktl-fabryka-s25

Gałąź codex-ktl-fabryka-s25, kod do 1f9c4ea4f3. Wynik offline pozytywny. Odbiór Unity pozostaje otwarty.

|Sprawdzenie|Przed|Po|
|---|---|---|
|Fabryka przy -ktl 1|factory=False w poprzednim odbiorze|Rejestracja w edytorze i przy inicjalizacji playera, runtime UNVERIFIED|
|Wybór KTL i obsługa zakończenia odczytu w playerze|2 blokady kompilacji warunkowej|0 blokad, opt-in przez flagę i wpis manifestu|
|Sceny knyszyn-w wymagane przez LabBuild|2|0|
|Odczyt archiwum|4027 OK, 7 błędów, 2 poza manifestem|4027 OK, 7 odrzuconych nagłówków, 2 poza manifestem|
|Nowe testy fabryki|0|2 EditMode i 2 PlayMode skompilowane, wykonanie w odbiorze|

Roslyn D107 skompilował Game.Core, Game.Rendering, Game.World i TileLab w obu wariantach oraz pliki nowych testów z NUnit. Pozostały ostrzeżenia CS0649 w WorldAtmosphere. Skrypt compile.ps1 i wynik compile.log. Cztery wskazane zestawy GIS dały 77/77 (budgets.log). Probe.cs i read.log dokumentują sprawdzenie katalogu, SHA256 plików, wersji i CRC. Dekompresja wszystkich sekcji próbki podlaskie-055-095 dała 4 krawędzie, 171 rekordów zabudowy i 1713 punktów. Nie są to pomiary wyrenderowanych obiektów.

WorldStreamer wybiera wpisy katalogu i zachowuje FailKtl → MarkMissing. KtlCatalog korzysta z MiniJson przeniesionego razem z meta. KtlRoot, KtlSurfaces i KtlPoints budują geometrię, pas kontaktu i instancje. TileGeometry udostępnia triangulację konturów, ContactStrip obsługuje zwalnianie w edytorze. KtlLab i LabBuild tworzą własną scenę. Pełny wykaz w files.txt.

## Ograniczenia i odbiór

GRF1 zawiera osie bez przekrojów, gotowych obrysów węzłów i rzędnych pasa koła. WORKING_VALUE obejmuje szerokości, pobocza, próbkowanie NMT, prześwit, obrysy wspólnych węzłów, parametry materiałów i słupów. Sprawdzić ciągłość na łukach, mostach i szwach. Pokrycie sekcji 3 nie jest wizualizowane. Budynki korzystają z płaskich dachów etapu 3. Drzewa korzystają z atlasów projektu. Budowa po odczycie jest synchroniczna na głównym wątku, koszt i pamięć UNVERIFIED. Manifest nie tworzy grafu sąsiedztwa. Streamer wymaga zgodnych ID i kotwic w istniejącym grafie. Lab ładuje jeden wskazany kafel niezależnie od grafu.

Lider ponawia codex-ktl-odbior-unity-s25 po zajęciu slotu heavy. Ustawić KTL_INPUT na F:\kamion-archiwum\ktl-podlasie. Uruchomić testy KtlFactoryTests oraz KtlFactoryPlayTests i TileLab.LabBuild.Build. Przykład z katalogu worktree po buildzie

    .\artifacts\codex-ktl-fabryka-s25\lab\Probe.exe -ktl 1 -ktlDir F:\kamion-archiwum\ktl-podlasie -ktlTile podlaskie-055-095

Lab kopiuje atlasy do StreamingAssets/KTLVegetation. Zewnętrzny player może użyć -ktlVegetation ze ścieżką do art-source/world/vegetation. Sprawdzić warianty URP Lit i High clear/overcast. Poprzedni odbiór zatrzymał się przed renderem. W ramach D107 nie uruchamiano Unity, nie ma pomiaru aktywacji, wykonania testów Unity, PNG ani porównania przed/po. Nie włączać domyślnie przed TAK.
