# Ruch uliczny AI — projekt D103

Propozycja do przeglądu, stan gałęzi 1c6849a17. [D103](../11_DECYZJE_WLASCICIELA.md) otwiera najpierw kolumnę, ruszanie i kolejkę na scenach testowych. Kolejne etapy poniżej są planem. Bez importu świata, pieszych, zaparkowanych aut i włączania ruchu w grze do osobnej decyzji lidera.

## Co przejąć z fali 16

W tym drzewie są Gameplay/DrivingLabLayout.cs, Gameplay/DrivingLabBootstrap.cs, Editor/Setup/DrivingLabSceneBuilder.cs i Tests/PlayMode/DrivingLabSceneTests.cs pod game/Assets/_Project. Brak Gameplay/Traffic, TruckBayFit.cs i samych kart g16-kolumna/g16-kolejka. Ocena dotyczy [kontraktów backlogu](../owner/BACKLOG-S22.md), implementacja i nazwy API UNVERIFIED.

- g16-kolumna / B-334. Zachować FollowingController jako jedyne źródło sterowania odstępem. Test prostej bez gracza sprawdza kolejność, rozłączne obrysy i wznowienie przez ogon. Nie wykazuje zachowania po zmianie lidera na łuku ani przy różnej długości aut. Adapter ma podawać wolny dystans między obrysami wzdłuż pasa.
- g16-kolejka / B-335. Najpierw B-309 (TruckBayFit z zapasem, dokładne minimum przechodzi) i B-334. BayQueue rozstrzyga równoczesne żądania ostatniej zatoki, przegrany jedzie dalej, zwolnienie po wyjeździe. Sprawdzić anulowanie po utracie kafla i odtworzeniu zapisu. Nie powielać kolejki ani edytować FollowingController w obu zadaniach.
- Przed integracją porównać rzeczywiste podpisy i testy z tym kontraktem. Brak zależności blokuje adapter, nie uzasadnia drugiej implementacji. Nowe próby budować w pamięci na wzór DrivingLab, bez zapisu wspólnej sceny.
