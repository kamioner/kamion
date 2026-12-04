# ADR draft B-260 — Wspólna geometria krawędzi terenu LOD

Status proponowany. Powiązane ADR 0211, 0214, 0275 i 0353.

## Kontekst

Filtry obszaru drogi działają na końcowych rzędnych i maskach po stronie jednego
kafla. Zgodność źródłowego NMT nie gwarantuje zgodności przyjętej geometrii.
Połączenie różnych LOD wymaga zgodności całych odcinków krawędzi, w tym między
wspólnymi wierzchołkami. Stosowane dotąd spódnice zasłaniają szczeliny.

## Decyzja

Kafel eksportuje migawkę obwiedni dolnej swoich czterech LOD po lokalnym
konformowaniu i cięciu tunelu. Generator planu łączy pełne wspólne krawędzie na
lattice 1 m w EPSG:2180. Dla każdej komórki 8 m zaczyna od ograniczeń wysokości
w punktach końcowych. Jeżeli ich interpolacja wznosi się nad obwiednię, oba
końce obniża o największe przekroczenie. Wspólny punkt komórek przyjmuje
większą korektę. Porównanie co 1 m wystarcza, ponieważ wszystkie wejściowe
odcinki mają w tych punktach swoje załamania.

Wysokość kotwy jest zaokrąglana w dół do wielokrotności 8 mm. Liniowa
interpolacja co metr daje wartości w pełnych milimetrach, zgodne z zapisem
pozycji w GLB. Na szwie biorą udział wszystkie kroki 1/2/4/8 m. Wspólne
narożniki używają najniższej wartości spośród zgłoszonych kafli. Kafel weryfikuje
skrót swojej migawki przed nałożeniem planu. Manifest świata zapisuje SHA-256
planu do kontroli, czy oba eksporty powstały z tego samego uzgodnienia.

## Konsekwencje

- Ten sam plan podaje rzędne eksportu, podłoża instancji oraz kolizji 4 m.
  Układ powierzchni i spódnic zachowuje liczbę wierzchołków i trójkątów. Przy
  stałej triangulacji obniżenie wierzchołków zachowuje dotychczasową rezerwę
  pod drogą także pomiędzy próbkami.
- Proces ma dwa przebiegi. Pierwszy kończy się przed eksportem produktów
  świata. Po zebraniu migawek obie strony trzeba wyeksportować z tym samym
  planem. Zwykła komenda pojedynczego kafla daje dotychczasowy eksport.
- Wariant dotyczy pełnych krawędzi na wspólnej siatce. Przy publikacji trzeba
  objąć planem sąsiadów przy zmienionych narożnikach i sprawdzić szwy z
  brzegiem partii. Budżet czasu pełnego eksportu pozostaje `UNVERIFIED`.
- Obwiednia wybiera niższy wariant, więc wpływ na dopasowanie rowów i flansz
  wymaga odbioru wizualnego. Przy mierzonej zmianie rzędu 2 m pilota należy
  sprawdzić z bliska przed szerszym wdrożeniem. Oświetlenie szwu jest osobnym
  zakresem B-259.

Syntetyczna regresja i pomiary archiwalnych GLB znajdują się w raporcie
`artifacts/codex-b260-s25/WYNIKI.md`.
