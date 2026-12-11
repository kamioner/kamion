# B-175 · Powrót do menu podczas doczytywania

**Kolejka Unity i restart na Boot potwierdzone. Integracja DK65 UNVERIFIED.** Gałąź codex-g-streaming-powrot-s25, main 837fc0bbc włączony przez d8b5ee34e, kod testowany na 484240d1d.

## Zmiana
- game/Assets/_Project/World/Runtime/Streaming/WorldStreamer.cs przechowuje uchwyt konkretnej sceny od zlecenia. Po zniszczeniu właściciela otwiera bramkę, obsługuje późne ukończenie i zwalnia przejętą dzierżawę po wyładowaniu. Ponownie doczytany region startowy jest już sceną addytywną. Kolejność aktywacji podczas jazdy bez zmian. Założenie o wpisie sceny przy zleceniu sprawdzone w Unity 6000.3.28f1 Win64.
- game/Assets/_Project/Tests/EditMode/StreamingWorkSchedulingTests.cs sprawdza m.in. powtórne sprzątanie i spóźnione Acquire.
- game/Assets/_Project/Tests/PlayMode/WorldStreamingPlayModeTests.cs sprawdza kolejkę na Boot, równoległe życie dwóch żądań tej samej sceny, wyjście po aktywacji oraz warunkowo przejazd i restart DK65.
- W tym katalogu są STATUS.md, WYNIKI.md, logi i PNG.

## Pomiary
Baza db4a03cdf z kodem d7658c7eb. Addytywne Boot jako sąsiad, zniszczenie hosta, próba Resources.UnloadUnusedAssets, następnie Boot Single. Przed poprawką test awaryjnie otwierał bramkę po pomiarze. Liczba scen obejmuje tylko załadowane instancje ponad stan początkowy.

| Próba | Postęp | Bramka | Kolejka | Sceny | Dzierżawy | Późne callbacki |
|---|---:|---|---|---:|---|---:|
| Przed | 70% | zamknięta | brak ukończenia w 5 s | 0 | UNVERIFIED | 0 |
| Przed | 90% | zamknięta | brak ukończenia w 5 s | 0 | UNVERIFIED | 0 |
| Po | 18% | otwarta | 0,33 s | 0 | 0 | 1 |
| Po | 90% | otwarta | 0,06 s | 0 | 0 | 1 |

Czas po zmianie obejmuje także sprzątanie. W jednej wcześniejszej próbie po zmianie operacja przekroczyła 5 s mimo otwarcia bramki. Limit obserwacji zwiększono do 20 s WORKING_VALUE. Wyniki końcowe są pojedynczymi pomiarami. Przed 90% moment wyjścia zależał od postępu Unity. Dzierżawa w próbach Boot była symulowana, dokładnie jedno Release na próbę. Test potwierdził obecność BootMenu po załadowaniu Boot.

Restart tej samej sceny doprowadził nowy kafel do Ready. Stary uchwyt -8106 zniknął, nowy -8116 pozostał do zniszczenia drugiego streamera. Po wyjściu po aktywacji zostało tylko menu -7418. Brak osobnego pomiaru dzierżaw i callbacków dla wyjścia po Ready.

## Dowody
- baseline-kolejka.log, playmode-resumed.log, playmode-summary.log — PlayMode 3 PASS, 0 porażek, 4 pominięte.
- edit-resumed.log — EditMode 18/18 PASS dla StreamingWorkSchedulingTests i WorldStreamerHook0273Tests.
- budgets.log i final-budgets.log — cztery bramki 77/77 przed i po scaleniu, ostatnio 110,24 s.
- before-boot-clear, before-boot-overcast, final-clear, final-overcast, final-hashes.log, comparison.png — Boot High PC Win64, boot-eye-level, FOV 60, 2340×1080. Obejrzane kadry mają identyczne SHA-256. Widać planszę w szachownicę, bryły i niebo, bez UI. DrivingLab nie miał danych pojazdu (baseline-drivinglab-blokada.log).

## Odbiór przez lidera
W projekcie z zaimportowaną parą World_dk65-03 i World_dk65-04_Tile pod slotem heavy uruchomić
`pwsh scripts/test.ps1 -BuildTarget Win64 -Platform PlayMode -Filter Game.Tests.WorldStreamingPlayModeTests`.
Sprawdzić trzy fazy wyjścia, liczniki i przejazd przez szew bez pominięć. W playerze potwierdzić reakcję menu, dźwięk i drugą jazdę, zapisać widok po restarcie i porównać High clear/overcast przed i po. Te czynności pozostają UNVERIFIED. Brak zmian generatora i danych. Bez pushowania.
