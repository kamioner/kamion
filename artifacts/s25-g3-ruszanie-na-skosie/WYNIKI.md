# B-245 · PASS · codex-g3-ruszanie-na-skosie-s25
Baza 092d75bec63f9fb220541c5949dbab42acc19908, .NET 602f480fa, PlayMode 0e61fbeb5. Test bazowy i JSON bez różnic względem 6da433c56 i c4ba86cd503d.
Przed próbą Unity UNVERIFIED. Po próbie Unity 6000.3.28f1 Win64 PlayMode 3/3 PASS. Bez zmian HSA, scen i JSON.
40 t, suchy asfalt, płyta na y = −500 m, +6% Z, 0/−3/+3% X, Drive, hamulec 100% do 2 s, potem gaz 100% do 10 s. Krok 10 ms.
W obu środowiskach HSA 1→0 w kroku 212 (2,12 s). Pary poniżej to .NET → PlayMode, naciski obu pojazdów i prędkość w chwili zwolnienia HSA.
|wariant|L kN|P kN|km/h|cofnięcie mm|bok po 10 s mm (+prawo)|min 8–10 s km/h|
|---|---|---|---|---|---|---|
|zero|195,822→196,319|195,822→196,319|−0,00282→−0,00703|0,091→0,344|0→0|16,343→16,287|
|rise_left|179,168→178,660|212,768→213,374|−0,00311→−0,00802|0,064→0,321|190,675→188,600|16,342→16,287|
|rise_right|212,768→213,374|179,168→178,660|−0,00311→−0,00802|0,064→0,321|−190,675→−188,608|16,342→16,291|
Od 2 do 10 s maks. bezwzględne różnice L/P w kN kolejno 1,975/1,975, 1,656/2,501 i 2,501/1,656. Maks. różnica boczna 2,074 mm. Stan HSA zgodny w każdej porównanej próbce.
WORKING_VALUE z JSON — cofnięcie ≤50 mm, HSA 2,01–4,02 s przy −0,5…3,7 km/h, obie strony ≥1 kN, |L−P| ≤1 kN na zerze, niższa strona ≥1 kN cięższa na skosie, min. 10 km/h od 8 s, silnik nie gaśnie. Brak progu dla znoszenia i różnic między środowiskami.
Ślady dotnet-*.csv i play-*.csv po 1000 wierszy. Przemieszczenia w poziomie od kroku 200 względem pierwszego kierunku. Wcześniejsze pozycje PlayMode względem początku płyty, .NET względem kroku 200.
Dowody w katalogu raportu. dotnet.log 12/12, unity.log i playmode-20261212-081755.xml 3/3, gis.log 77/77. full.log 424/425 FAIL (BodyContactTests.Solve_DoesNotAllocate 2640 B zamiast 0), recheck.log 1/1 i repeat.log 425/425 PASS. Przyczyna UNVERIFIED.
Zmiany w HillStartCrossSlopeTests.cs, B245Wave3Tests.cs z .meta i STATUS.md. Odtworzenie po ustawieniu B245_TRACE na istniejący katalog absolutny — dotnet test tools/physics-runner/Tests oraz pod slotem heavy po sprawdzeniu PHONE_RUN pwsh scripts/test.ps1 -Platform PlayMode -BuildTarget Win64 -Filter B245Wave3Tests.
Lider — sprawdzić w docelowym buildzie z Tractor4x2_TRAKT. VQA High clear/overcast UNVERIFIED, brak prefabu i zmian obrazu.
