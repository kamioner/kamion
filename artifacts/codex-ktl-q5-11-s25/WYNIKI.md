# Q5-11 — 121-090, D107 offline

**Łatka sprawdzona na kopii. Brak integracji i odbioru Unity.** Na HEAD zadania brakuje KtlRoot i dekodera Q5-05. Sprawdzono gałęzie Q5-04 5a4e449592 (streamer), Q5-05 764a752299 (fabryka i pokrycie), Q5-06 9fdc33fb40 i Q5-07 ddb5ca3f18 (bez nowych plików C# w różnicy względem wspólnej bazy). Zależnością kodu jest komplet Q5-05 wraz z rejestracją fabryki. Lider powinien uzgodnić WorldStreamer z Q5-04.

## Zmiana

water.patch zmienia KtlCover.cs i KtlRoot.cs, dodaje KtlWater.cs, EditMode/KtlWaterTests.cs i PlayMode/KtlWaterPlayTests.cs oraz trzy .meta. KtlRoot.Build → Rasterize sekcji 3, kind 5 → parzystość przecięć wszystkich pierścieni → PublishStrip sekcji 4 → przycięcie trójkątów NMT do pasów wody → PublishWater. Osobny nieprzezroczysty URP Lit, kolor Q5-05, gładkość 0,72 i odstęp 0,08 m WORKING_VALUE. Brak nowego collidera i zmian danych. Powierzchnia podąża za NMT, więc lokalne błędy wysokości mogą być widoczne. Nie wyznaczano jednej rzędnej hydrologicznej jeziora.

## Wynik

Próbka podlaskie-121-090.ktl SHA256 127595FAE45CAC499577C957478313FCB99DE69F0E2E351FB3C8AE2BEE409EF2. Przed zmianą Q5-05 kolorował NMT, osobna geometria wody miała 0 trójkątów i 0 m² według kodu. Po zmianie 4 fragmenty, 442143 trójkąty, 226558 wierzchołków. To dodatkowy koszt do pomiaru w playerze. Pole pierścieni 2363393,0352 m² (56,34768% gruntu), pole trójkątów 2363393,0331384763 m². Błąd bezwzględny 0,002062 m². Tolerancja pierwszego rzędu to obwód 13724,53445 m razy pół przekątnej komórki 0,04 m, czyli około 388,19 m². Udział pikseli UNVERIFIED.

Odstęp pionowy w wierzchołkach od płaszczyzn źródłowych trójkątów po konwersji float 0,07997469–0,08002437 m. Wewnątrz trójkąta różnica jest liniowa. Sekcja syntetyczna 64 m² z wyspą 16 m² dała 48 m². Test nachylonego terenu sprawdza brak przecięcia wnętrza wyspy i końce wspólnej krawędzi. Nie mierzy szwu w pikselach.

## Odtworzenie i ograniczenia

Z katalogu worktree w PowerShell 7 uruchomić
```
pwsh -File artifacts/codex-ktl-q5-11-s25/offline.ps1
```
Skrypt odtwarza kopię z Git, sprawdza i nakłada łatkę. .NET 10 kompiluje KtlReader, wybrane metody dekodera i NMT, TerrainJobs.Grid/Writer, KtlWater i oba testy z DLL Unity i NUnit. Probe.txt zastępuje NativeArray tablicami, pomija koronę drzew, Jobs i obiekty sceny, wywołuje test geometryczny oraz mierzy bufory przed publikacją. Pełna kompilacja projektu i wywołanie KtlRoot.Build w Unity pozostają UNVERIFIED. Wyniki w probe.log i budgets.txt (77 passed, 78,31 s).

## Dalej

Po integracji Q5-05 na gałęzi lidera sprawdzić i zastosować
```
git apply --check artifacts/codex-ktl-q5-11-s25/water.patch
git apply artifacts/codex-ktl-q5-11-s25/water.patch
```
Q5-19 wykonuje EditMode i PlayMode oraz pomiary kosztu publikacji, pamięci i klatek. Porównać przed i po z codex-ktl-odbior-unity-s25/retest/final, photos/cameras.txt i seams z KtlReview, pozycje, FOV i cel bez zmian, Win64 D3D11 High 1280×720 clear i overcast. Sprawdzić migotanie w ruchu, zielone łaty, wyspy, zniekształcenia NMT i szwy. Kadry dodatkowe osobno. Bez Unity, build_world i renderu w Q5-11.
