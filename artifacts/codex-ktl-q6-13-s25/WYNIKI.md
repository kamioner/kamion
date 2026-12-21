# Q6-13 • odbiór wizualny pozytywny, koszt playera otwarty

Gałąź codex-ktl-q6-13-s25, kod 087b9928d2. KtlCover.cs zmienia jedynie wypełnienie FIELD. Usunięto trzy fale. Dwie skale interpolowanej zmiany tonu i odstęp 32 m w wierszu są WORKING_VALUE. Kolor i typ uprawy pozostają ilustracyjne. Brak danych o kierunku rzędów. Bez zmian geometrii, archiwum i aktywacji KTL w zwykłym playerze.

## Obraz
Win64 Probe, GTX 1070 D3D11, High 1280×720, import High materialTier Medium. Obejrzano [clear przed](before-clear.jpg) i [po](after-clear.jpg), [overcast przed](before-overcast.jpg) i [po](after-overcast.jpg). Kolejność wierszami jak w tabeli. Baza codex-ktl-q5-20-s25/photos, 8/8 pozycji i celów zgodnych w cameras.txt. W obu pogodach zniknęły regularne rzędy i prostopadłe fale. Pozostały rozległe, mało szczegółowe powierzchnie, szczególnie 082-085 i 087-063. Nie oceniano z kabiny. Szare tło to izolacja kafla.

## Pomiary
|Kafel|FIELD w tekselach|Błędy przed → po|Średnia bezwzględna różnica R sąsiadów przed → po|CPU .NET ms przed → po|Fabryka Win64 ms Q5-20 → Q6|
|---|---:|---:|---:|---:|---:|
|109-078|977746|0 → 0|2,5828 → 0,0881|16,34 → 17,85|449,153 → 629,912|
|082-085|951650|0 → 0|1,1198 → 0,0856|14,82 → 14,16|285,105 → 395,758|
|087-063|886499|0 → 0|2,3393 → 0,0871|14,27 → 13,50|272,406 → 363,904|
|080-080|872702|0 → 0|1,2610 → 0,0866|14,25 → 13,10|394,988 → 564,942|

masks.ps1 porównuje bazę 3e33bf7237 i bieżący CoverPixels. Niezależne całkowitoliczbowe przecięcia pierścieni sekcji 3 KTL w centrach 2 m. Zgodne 3 688 597/3 688 597 FIELD, 28 otworów, zero zmian poza FIELD na 4 194 304 sprawdzonych tekselach, ponowienie identyczne. Sąsiedztwo poziome i pionowe FIELD w buforze sRGB. To miara kontrastu lokalnego. Brzegi wód, miedze, korony i filtracja GPU poza testem. Nie zweryfikowano zgodności samego KTL z surowym BDOT. Mediana 9 pomiarów po rozgrzaniu w .NET Release, initial.txt przed optymalizacją. Win64 mierzy pełną synchroniczną fabrykę raz na kafel. Wszystkie czasy wyższe, przyczyna UNVERIFIED. Potrzebne A/B na identycznej integracji. Cztery wymagane zestawy GIS 77/77 w budgets.txt.

## Odtworzenie i przekazanie
Z katalogu worktree uruchomić pwsh artifacts/codex-ktl-q6-13-s25/masks.ps1 oraz pwsh artifacts/codex-ktl-q6-13-s25/lab.ps1. Cztery SHA sprawdzone z manifestem F:, prywatny podzbiór. Pierwszy probe=3 odrzucił pełny manifest na 077-093 i zgłosił brak UV brzozy. Próba w ukrytym oknie dała czarne PNG, odrzucona. Finalny probe=0, slot heavy zwolniony. Skrypt na czas budowy ogranicza KtlReview i stosuje sprawdzenie kanału UV bez kopii CPU, potem odtwarza oba pliki. Lider musi zintegrować poprawkę PointRenderer z Q5-20 i ponowić pomiar czasu przed akceptacją. Brak EditMode, PlayMode i niezależnej recenzji. Przywrócono śledzone skutki uboczne Unity, pozostawiono nieśledzone .meta.
