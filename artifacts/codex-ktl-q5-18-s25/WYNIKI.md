# Q5-18 | wynik offline, odbiór otwarty

Baza 34560b196c zawiera Q5-04–07. Q5-06 zostawiło adapter w profiles.patch. Włączony w KtlSurfaces.cs, z kontrolą typu liczb. Krawędzie asfaltu i żwiru korzystają z tych samych rzędnych i przekątnej co ContactStrip. Materiał Gravel pozostaje dotychczasowy. road_profiles.py interpoluje po trójkątach NE–SW w pełnych komórkach 2 m. Stare GRF1 bez profiles_delta_cm zachowują poprzednią ścieżkę. Brak Q5-17, potwierdzenia drogi gminnej i seryjnego eksportu profili. integration.patch obejmuje kod i testy względem bazy. Sprawdzono na kopii źródeł i git apply --reverse --check na wyniku. Nie stosować ponownie adaptera Q5-06.

## Pomiary

- 092-091 / 092-090, EPSG:2180 760602,20 / 576767, residential. Rozjazd końców w planie 7,62 cm wg Q5-06 joins.csv → 0 cm, zgodne 5/5 XYZ. Rzędne skrajne 122,47 i 122,30 m. Model przy tym samym XY i tej samej koronie, dawny spadek -5% na 75 cm po zaokrągleniu WORKING_VALUE, daje względem NMT -4 i +13 cm → 0 i 0 cm. To porównanie modelowe, nie pomiar starego playera.
- sample.log i roslyn.log. Sześć oryginałów 092-092…087 odczytano bez zapisu do archiwum. Lokalne KTL po encode/decode → GRF1 → MiniJson → fragment Roads do konstrukcji ContactStrip → porównanie indeksowanych XYZ z Geometry.Quad. 288488/288488 zgodnych trójkątów, 144244 żwirowe, zero odwróconych. Ułamkowe cm odrzucone 6/6. Na obu stronach łuku po obu stronach styku 68/68 pojedynczych przecięć pionowych z kontaktem drogi, zero luk i podwójnych trafień, max 2,72 mm od modelu liniowego, tolerancja 3 cm WORKING_VALUE. Sondy nie obejmują całego terenu.
- .NET 10 na kopii z DLL Unity i NUnit. Kompilacja obu nowych metod w KtlFactoryTests.cs i KtlFactoryPlayTests.cs ze zastępczym atrybutem UnityTest i sygnaturą Build. Height w próbie C# to 130 m WORKING_VALUE wyłącznie do kontroli zakresu. Rzędne profili pochodzą z NMT w Pythonie. Bez kompilacji całej gry. budgets.log 77/77.

## Odtworzenie w worktree

    $a='artifacts/codex-ktl-q5-18-s25'
    $env:PYTHONPATH="$pwd/$a/deps;$pwd/tools/worldgen"
    cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd $a/check.py F:/kamion-archiwum/ktl-podlasie
    pwsh -File $a/run.ps1
    $env:KTL_PROFILE_INPUT=(Resolve-Path $a).Path

Lokalne deps zawiera lz4 4.4.5. KTL i JSON są odtwarzalne, poza commitem. Lider musi uzgodnić format z Q5-17, potwierdzić ID i klasę oraz przeliczyć komplet sąsiadów i manifest w kopii. Powtórzyć próby na docelowych profilach. Q5-19 ma uruchomić EditMode i PlayMode z KTL_PROFILE_INPUT oraz przejazd kołem. UNVERIFIED pozostają PhysX, rzeczywiste podparcie, przenikanie NMT między stacjami, styki grubych komórek, przejście materiału i detail-3. Bez Unity, build_world i renderów. Porównać retest/final na tych samych photos/cameras.txt i seams KtlReview, pozycjach, FOV i celach, Win64 D3D11 High 1280×720 clear i overcast. Dodatkowe kadry osobno.
