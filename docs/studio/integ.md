# Odbiór etapu 2 na Win64 High

26 grudnia 2026, `studio-integ`, Unity 6000.3.28f1. Pełny raport, 25 PNG,
wiersze `[STARTUP]` i pomiary klatek są w `artifacts/studio/integ/` w głównym
katalogu Kamiona. Punktem wejścia jest `WYNIKI.md`.

Prywatny build `6aac5efbce`, zawartość `29930dcc2295`, zawiera 14 kafli
z `Data/build_regions.etap2-trasa.json`. KTL wyłączony. Kompilacja przeszła,
budowanie zgłosiło 8 ostrzeżeń shaderów. Na końcowym playerze bez sondy
sprawdzono rozruch i zgodność obrazu menu w 1080p.

Na kopiach pomiarowych sonda wysyłała zdarzenia klawiatury Unity Input System.
Każdy proces miał odrębny `KAMION_DATA_DIR`. Dwa przejazdy 1× bez myszy
zakończyły się rozliczeniem `etap2-powrot`, przyjęciem `etap2-tam`
i wznowieniem z saldem 214,15 zł po restarcie. Drugi przejazd obejmował
poprawkę odstępu pod wypłatą w 720p. Fizyczna klawiatura pozostaje UNVERIFIED.

W pomiarze na `fb6ca74b44` od wyboru do sterowania upłynęło 8,934 s w 1080p
i 8,508 s w 720p z pauzą na kartę. Od drugiego Entera odpowiednio 103 i 90 ms.
Na pełnej trasie w 1080p jedna klatka po przejęciu sterowania przekroczyła
100 ms przy aktywacji `dw669-wiadukt` (113,188 ms).

| Zestaw | Wynik |
|---|---|
| Runnery | 1100/1100 oraz clock-runner. W powtórce pojedynczy błąd alokacji, potem 5/5 prób i 482/482 fizyki. Przyczyna UNVERIFIED. |
| EditMode | 3145 zaliczonych, 141 pominiętych, 0 błędów. |
| PlayMode przed ostatnią korektą odstępu | 781 zaliczonych, 50 pominiętych, 3 nierozstrzygnięte, 4 znane błędy KTL. Pominięte i nierozstrzygnięte UNVERIFIED. |
| Testy uzupełniające | 9/9 oraz 4/4 testy wypłaty po korekcie odstępu. |

## Drugi odbiór studia na Win64 High

26 grudnia 2026, `studio-integ2` ze `studio-runda3` i `studio-integ`. Raport,
42 oryginalne PNG 1920 × 1080, pomiary i skrypt `GRA.ps1` są w
`C:/Users/matma/Documents/Claude/kamion/artifacts/studio/integ2/`.
Player `cda60ab960`, zawartość `2101cbdddfd0`, 14 kafli etapu 2, KTL wyłączony.
Wersja bez sond uruchomiła menu. Przejazdy wykonano w prywatnych kopiach
playera z sondami, w tempie 1× i na oddzielnych zapisach.

### Co obejrzeć w grze

1. W nowej firmie obejrzeć tło ładowania, pojedynczą kartę „Opakowania
   zwrotne” z mapą nad kartą i czasem ok. 33 min. Po „Jadę” jest pogodnie.
   Własny wybór światła ma zachować poprzednią wartość. Sprawdzić podpowiedź
   postojowego, brak przycisku klaksonu i komunikaty dyspozytora przed
   wiaduktem, rondem i przystankiem.
2. Przy bramie dojechać do żółtego pola. Podczas cofania obejrzeć tor
   naczepy i obie pary luster nad GPS i informacją o kursie. Zahamować S
   i otworzyć wybór klawiszem 2. Po puszczeniu S zaznaczone ma pozostać
   „Spróbuj od nowa”. Dwukrotnie powtórzyć nieudany manewr i wybrać
   „Oddaj placowemu”. Przy rampie ma zostać jedno polecenie rozładunku.
3. Porównać ujęcie po pomocy z samodzielnym cofaniem. Tylko rzeczywisty
   manewr ma zostawić ślad. Na wypłacie sprawdzić kwotę, zysk, saldo i ofertę
   nad kosztami. Wybrać „Biorę”, dojechać po palety, zatrzymać się, wyjść
   przez pauzę do menu i wybrać „Kontynuuj”. Osobno zamknąć wypłatę
   i otworzyć „Zlecenia”. Zrzuty 23–34 pokazują obie ścieżki.

### Wynik i ograniczenia

- „Przejmij zestaw” pozostaje wyłączony. Zestaw na DW678 stał na asfalcie
  przy dwóch wolnych pasach, ale zajmował pas zjazdowy. Od przejęcia
  sterowania do zdjęcia wypłaty minęło 15 min 12 s z dwiema pomyłkami
  i placowym. Próbna karta ma teraz mapę, trzy ronda i ok. 16 min.
  Zapasowy plac pozostaje UNVERIFIED. Po wznowieniu drugiego kursu
  zostało 85,55 zł, na kopii zapisu z rundy 1 odczytano 214,15 zł.
- Klawiatura i pad były symulowane w Input System. Osobną próbę śladu
  wykonał sterownik po torze cofania. Fizyczne urządzenia, trzy pełne
  trasy z rzędu i brak wycieku w długiej sesji pozostają UNVERIFIED.
  Po trzech końcówkach z kopii zapisu i trzech powrotach do menu pamięć
  Unity wzrosła o 0,26 MiB względem pierwszego powrotu.
- Na odcinku 1,1 km bez ruchu 5 klatek przekroczyło 40 ms i żadna 100 ms.
  Z ruchem odpowiednio 8 i 1, najdłuższa 359 ms. Przyczyna UNVERIFIED.
  W Mono usunięto alokację przy sortowaniu czasów klatek. Po poprawce
  w dodatkowej próbie z ruchem p95 wynosi 0 B, ale 77 z 7574 klatek
  nadal zawiera alokacje, m.in. przy wczytywaniu kafla.
- .NET 1265/1265 i clock-runner. EditMode po poprawce luster 3148 zaliczonych,
  141 pominiętych, 0 błędów. Po zmianie statystyk dodatkowo 9/9.
  Pełny PlayMode dał 810 zaliczonych, 50 pominiętych, 3 nierozstrzygnięte
  i 6 błędów. Dwa testy spoza KTL poprawiono i powtórzono w serii
  z 47 zaliczonymi i jednym pominiętym. Cztery znane błędy KTL pozostają.
  Pełna powtórka PlayMode po zmianach pozostaje UNVERIFIED.

## Trzeci odbiór studia na Win64 High

Wydanie `9c0faec349` z 26 grudnia 2026, 14 regionów trasy DW678, KTL wyłączony.
Zrzuty, tabela obietnic, wyniki testów i pomiary są w
`artifacts/studio/integ3/WYNIKI.md` w katalogu wyników studia.

- Nową grę otwiera „Przejmij zestaw”. Na żwirze przy rondzie sprawdzenie
  podłoża przenosiło zestaw na drogę. Wybrałem asfaltowy plac przy
  Mazowieckiej (773660, 586474, 41°). Do magazynu GPS liczy 5288 m.
- Ładowanie ma lewy panel. Pauza zostawia widok jazdy. Zlecenia pokazują
  dostępną pracę, a poza strefą odbioru kierują do pobliskiego załadunku.
  Karta opisuje manewry. Tekst dyspozytora mieści się w dwóch wierszach.
  Przy rampie wskazówka kieruje w żółte pole. Ślad podaje metry.
- Karta i GPS liczą czas z ładunkiem i zapasem na manewr. Przy gotowości
  do rozładunku zapas znika. HUD i wypłata korzystają z jednego licznika.
  Wznowiona dostawa oznacza czas od wczytania. Zapis z rundy 2 wczytany.
- W Windows raport diagnostyczny zapisuje osobny wątek. Mapa przy zmianie
  regionu ponownie wykorzystuje już narysowaną siatkę. Opcjonalny zapis
  telemetrii używa krótszych partii i wznawia się po wymianie zestawu.
  W trzech spokojniejszych próbach na każdym z dwóch odcinków jedna
  z 26 467 klatek przekroczyła 40 ms (41,46 ms). W pełnej sesji EXE
  jedna z 132 628 klatek przekroczyła 100 ms (232,45 ms). Konkretne
  przyczyny tej klatki i dawnych 359 ms oraz 2,7 s pozostają UNVERIFIED.
  Zero alokacji całej gry w ruchu pozostaje UNVERIFIED.
- Kompilacja C# z Unity 6000.3.28f1, 1266/1266 testów .NET oraz clock-runner.
  Pełny EditMode dał 3149 zaliczonych, 141 pominiętych i 0 błędów.
  Pełny PlayMode dał 819 zaliczonych, 50 pominiętych, 3 nierozstrzygnięte
  i tylko 4 znane błędy KTL.

### Co obejrzeć w grze

1. Z placu sprawdzić w lusterku zapas przy słupku bramy i wjazd na rondo.
   Na karcie jest około 15 minut, w kabinie 13:27 i przyjazd 13:42.
   W drodze porównać tekst dyspozytora „Przystanek po prawej” z manewrem.
2. Przy Wiadukcie zatrzymać się w żółtym polu. Obejrzeć kamerę cofania
   i po samodzielnym manewrze napis „Najciaśniej”. Po pomocy placowego
   sprawdzić bieżącą godzinę przyjazdu oraz zgodność czasu z wypłatą.
3. Wybrać „Biorę”, podjechać 20 m do załadunku, zatrzymać się i dostarczyć
   palety. Po „Wystarczy na dziś” otworzyć zlecenia i sprawdzić „Prowadź”
   przy opakowaniach zwrotnych. Otworzyć pauzę i wrócić do menu.
4. Po zamknięciu i ponownym uruchomieniu porównać saldo i historię.
   W przejeździe 1× bez sondy, z zewnętrznym sterowaniem klawiaturą
   i pomocą placowego na obu rampach, czasy wyniosły 16 i 20 minut.
   Gra zliczyła po 12 miniętych aut i 0 kontaktów. Po pierwszej wypłacie
   było 86,85 zł, po drugiej i po restarcie 283,25 zł.

## Czwarty odbiór studia na Win64 High

26 grudnia 2026, gałąź `studio-integ4`, wydanie `8509465b93`. Do rundy 4
dołączyłem końcowe `studio-integ3`. Obie gałęzie działowe są w historii.
Wyniki, zdjęcia i pomiary są w `artifacts/studio/integ4` w katalogu
producenta. Otwórz `WYNIKI.md` i lokalną galerię `ZDJECIA.html`.

- Zdjęcie placu korzysta z ustawień obrazu kamery jazdy. Obniżyłem kadr.
  Początek kursu i ustawienie zestawu przy Mazowieckiej zostały bez zmian.
  Na wypłacie zysk jest pierwszy. Karta zasłania zegary, a obraz kamery
  cofania znika na czas rozliczenia. Na 32:9 otwarty panel narzędziowy
  ma osobne miejsce obok obrazu kamery.
- Instruktor ogranicza złożenie zestawu na wejściu w łuk przy Wiadukcie.
  Gdy po ruszeniu przez 1,5 s nie ma postępu mimo gazu, prosi o zatrzymanie.
  Nowa lekcja zastępuje poprzednią w tej samej klatce. Prośba o postojowy
  czeka na uspokojenie zawieszenia, a Enter na 0,75 s ciągłej gotowości
  do rozładunku. Warunki odbioru ładunku i format zapisu bez zmian.
- W sondzie na prawdziwej rampie kierowca reagował na tekst z ekranu
  i prędkość. Dwie serie po 15 ustawień dały 9 i 8 trafień, razem 17/30
  (56,7%). Siedem razy zestaw utknął, sześć razy nie dostał wskazówki.
  Przy 642 zmianach poleceń kierowania najkrótszy odstęp wyniósł 0,65 s.
  Po poprawce nie było krótkich powrotów poprzedniej wskazówki.
  To pomiar sterownika w grze. Skuteczność u początkujących UNVERIFIED.
- Pełny kurs w niezmienionym EXE, świeży profil, sterowanie klawiaturą
  z zewnątrz, 1600×900, 60 kl./s, ruch drogowy i telemetria. Gra pokazała
  5,3 km, 16 min, 5,1 l, 12 miniętych aut i 0 kontaktów z ruchem.
  Po dwóch próbach pomógł placowy. Zysk 86,85 zł utrzymał się po restarcie.
  Od ruszenia do zdjęcia wypłaty 2 z 61 609 klatek przekroczyły 100 ms
  (107,243 i 127,170 ms). Przyczyna skoków i zero alokacji całej gry
  w każdej klatce pozostają UNVERIFIED.
- Roslyn z bibliotekami Unity 6000.3.28f1, 1288/1288 testów .NET
  po powtórkach oraz clock-runner. Test alokacji kontaktu podwozia
  dwa razy nie przeszedł, później zaliczył trzy próby osobno i dwa pełne
  przebiegi fizyki. Przyczyna rozbieżności UNVERIFIED. EditMode po poprawce
  32:9 dał 3150 zaliczonych, 141 pominiętych i 0 błędów. PlayMode na
  wydaniu dał 828 zaliczonych, 50 pominiętych, 3 nierozstrzygnięte
  i wyłącznie 4 znane błędy KTL. Etap 3 pozostaje wyłączony.

### Co obejrzeć w grze

1. W Dyspozytorni i Liście przewozowym porównać 1280×720 i 1920×1080.
   Na placu przełączyć kamerę. W trasie sprawdzić zapowiedź, przygotowanie,
   numer zjazdu na rondzie oraz prędkość i limit 50. W skręcie ramię
   kierownicy potrafi zasłonić część cyfr. Otworzyć pauzę na wyjeździe
   z ronda, gdy GPS pokazuje około 420 m.
2. Przed przystankiem sprawdzić „Za przystankiem jedź 1 km prosto”.
   Przy Wiadukcie cofać ze środka żółtego pola. Porównać start pół metra
   w prawo, pod kątem −5° i 4 m dalej. Przy 7–14 m za startem instruktor
   milczał. Utknięcie wykrywa po fakcie.
3. Na postoju poczekać na „Potwierdź rozładunek”. Wcześniejszy Enter
   potrafi otworzyć mapę. Porównać zysk z kwotą za kurs i kosztem paliwa.
   Po „Wystarczy na dziś” sprawdzić w zleceniach „Prowadź” i dojazd 20 m
   do palet. Zamknąć grę i porównać saldo z historią po „Kontynuuj”.
