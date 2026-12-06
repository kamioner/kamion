# ADR — Kotwice niwelety na szwach buildu 12

Status proponowany. Powiązane ADR 0018, 0288, 0292, 0293 i 0319.

W opublikowanych GLB dziewięć par przekracza 0,10 m po sprowadzeniu pomiaru do
wspólnej krawędzi. Wśród przyczyn są różne piny NMT, jednostronna mediana przy
krawędzi rastra, czyszczenie terenu pod mostem oraz lokalne wiązanie łącznicy z
jezdnią zasadniczą. Na przeciętym pomoście w183625711 profil po stronie s8-03
schodzi do 103,577 m, podczas gdy surowy NMT na szwie ma 108,748 m. Podział kafli
rozwiązuje oba końce podniesionego profilu niezależnie.

W obu kaflach wpis autorski wskazuje węzeł i tę samą rzędną PL-EVRF2007-NH.
`seam_z_lock: true` przy autorskim `z` na węźle brzegowym utrzymuje tę wartość
we wszystkich przebiegach dopasowania, także w ponownym dopasowaniu do sąsiedniej
jezdni, profilach wiązanych i przebiegu z ograniczeniem prześwitu. Końcowa
rzędna jest warunkiem równania. Jeżeli jest sprzeczna z wymaganym prześwitem,
dopasowanie raportuje brak zbieżności, a QA podaje margines prześwitu. Zwykłe
nadpisania `z` zachowują dotychczasowe zachowanie.

Dla dwóch pomostów punktem odniesienia jest wyższa opublikowana połowa. Przy
różnych pinach NMT dobieramy pośrednią rzędną po zmierzeniu obu profili.
W wybranych przypadkach tego samego źródła punktem odniesienia jest wspólna
próbka NMT na samej krawędzi. Dla krótkiej końcówki w310634008 punktem odniesienia
jest poziom łącznicy Jeronik. Rzędne są `WORKING_VALUE`. Przebudowa wymaga
sprawdzenia podłużnych pochyłeń, prześwitów, połączeń z łącznicami i kolizji.
Wspólna próbka NMT usuwa również rzeczywiste uskoki 0,098 i 0,073 m, które po
odjęciu wpływu pochylenia mieszczą się w progu odbioru.

`qa/seam_z.py` paruje końce tego samego OSM way na wspólnej krawędzi. Prowadzi
sondę wzdłuż drogi do rzeczywistej krawędzi, rozróżnia pomost i jezdnię oraz
składa porównanie LOD0 i kolizji. Przy nakładających się powierzchniach zachowuje
zakres możliwej różnicy. Brak danych lub zakres przecinający próg wymaga
weryfikacji. Próg odbioru to 0,10 m.

## Dogrywka po integracji

Siatka NMT obejmuje obie skrajne współrzędne w każdej osi. Na wschodniej i
południowej krawędzi próbka korzysta z ostatniej kolumny lub wiersza.
Interpolacja zachowuje brak odczytu, gdy brakuje próbki o dodatniej wadze.
Węzeł w1525885356 odzyskuje 140,54 m NMT. Rzędna asfaltu po stronie
Mickiewicza pochodzi z opublikowanego przekroju Dojlid.

W Jeronikach `seam_crossfall` podaje przyrost rzędnej w metrach na metr
w kierunku rosnącej współrzędnej wspólnej krawędzi. Generator przelicza go
na lokalną oś poprzeczną jezdni i wygasza dopasowanie na dojeździe.
Wartość dla w310634008 jest `WORKING_VALUE` z przekroju pomostu DK65.
Przy w1178788226 autorska rzędna wewnętrznego węzła trójramiennego przenosi
część korekty z odcinka 2,443 m na dwa dłuższe ramiona.

`carriageway_priority` wskazuje dwie konkretne krawędzie na tym samym
dojeździe. Siatki renderu i kolizji tracą część wstęgi i pasów asfaltowych
krawędzi `clip_edge` w obrębie wstęgi i pasów asfaltowych `keep_edge`. Obliczenie
odbywa się osobno dla obu siatek. Rzędne i atrybuty pozostałych części
trójkątów są interpolowane z oryginalnej powierzchni. W Jeronikach wstęga
łącznicy w1151531629 przejmuje obszar nakładki jezdni S8 w305447699.
