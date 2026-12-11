# B-231 — STATUS

- Sprawdzono reguły, ADR 0302 i bieżący SHA `fc8c85a757771d099a3506e8f98b567c0b68f4c3`. HANDOVER nadal odnotowuje oczekiwanie na odbiór #12. Oczekuję na potwierdzenie zwolnienia zamrożenia i wskazanie bazy.
- Analiza statyczna potwierdza, że postęp jazdy może zmienić dane `Guidance` bez zmiany klucza pełnej mapy. Baza wykonawcza, odtworzenie w Unity i odbiór mają status `UNVERIFIED`.
- Po potwierdzeniu bazy najpierw sprawdzić `git rev-parse HEAD`. Po sprawdzeniu `PHONE_RUN` wykonać `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-eta-na-mapie` i zacząć od próby bazowej przed zmianą kodu.

- Wznowiono od `122bf804d` po decyzji lidera. Dodano regresję z próbkami z rzeczywistego trackera na syntetycznej trasie 2 km, ze stałą pinezką. Lokalny projekt ma sceny Boot i DrivingLab, bez importu korytarza.
- Następny krok po zwolnieniu slotu: `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter FullMapEtaTests` na kodzie bazowym.
- Próba EditMode używa refleksji również do sprzątania EventSystem, zgodnie z zależnościami asmdef. Następna komenda: `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter FullMapEtaTests`.
- Rozdzielono odświeżanie tekstu korytarza od przeliczania panelu. Pokryto wyświetlany dystans i minuty, 20 gęstych próbek, utratę ETA, planowanie, dojazd i anulowanie.
- Następne komendy pod slotem heavy: `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter FullMapEtaTests.OpenMapShowsProgressWithSamePathAndPin` z bazowym FullMapView, potem `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter FullMapEtaTests` z poprawką.
- Sprawdzono nazwę assembly EventSystem w zainstalowanym pakiecie UGUI i poprawiono odwołanie testu. Następna komenda: `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter FullMapEtaTests` w kolejce heavy.
- Dodano jawną próbę PNG z zasobami nawigacyjnymi Kleeberga → Tykocin, ze stałym zoomem i postępem 100/1000 m. Następna komenda pod slotem heavy: `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter FullMapEtaTests.CaptureCorridorAtFixedZoom` przy ustawionym KAMION_ARTIFACTS_DIR.
- Bazowa próba Win64 EditMode na FullMapView z `122bf804d` odtworzyła usterkę (1/1 test niezaliczony na drugiej próbce). Wejścia i wynik w `baseline-run.log`. Następna komenda: `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter FullMapEtaTests` z poprawką.
- Pierwszy przebieg z poprawką przeszedł 5/5, w tym PNG przy stałym zoomie. Unity zapisało pauzę do TimeManager.asset, przywrócono plik i dodano jawne Close w sprzątaniu testu. Drugą próbkę PNG przesunięto na 1500 m, aby oba pola mogły zmienić się w tym samym ujęciu. Następna komenda: `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter FullMapEtaTests` z ustawionym KAMION_B231_CAPTURE_DIR.
- Próba PNG korzysta z jednego zestawu parametrów postępu do sprawdzenia długości trasy i pobrania obrazów. Następna komenda: `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter FullMapEtaTests` z ustawionym KAMION_B231_CAPTURE_DIR.
- Cztery bramki budżetowe uruchomione przez wgpy.cmd dały 77/77 PASS w 133,55 s. Następna komenda: `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter FullMapEtaTests` z opcją zapisu zrzutów.
- Uwzględniono koniec trasy częściowej po błędzie planowania. Dojazd na takim odcinku nie wyświetla „Cel osiągnięty”. Następna komenda: `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter FullMapEtaTests` w kolejce heavy.
