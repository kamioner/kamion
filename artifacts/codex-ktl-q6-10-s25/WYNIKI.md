# Q6-10 · odbiór częściowy

Win64 D3D11 High 1280×720, materialTier Medium jak w Q5-20. Import dw678-11 i knyszyn-w, BakeTrees, dwa LabBuild.Review i player zakończone kodem 0. Tylko lab, slot heavy zwolniony. Obejrzano [clear](clear.png) i [overcast](overcast.png), przed po lewej. Góra detail-1 na 092-092, dół 090-108. [Przegląd Q5-20](before.jpg) i [po](after.jpg). Oryginały własnej pary w pre i photos, identyczne cameras.txt. Pierwsze czarne zrzuty z ukrytego okna odrzucono. Sonda KtlReview uruchamiała Inspect dla dwóch plików candidate Q5-07 i celowała w trafienie na granicy. Detail-1 ma pozycję i cel Q5-20, ale bez przejazdu i pełnego streamingu. Osobny visual-qa.ps1 nie był użyty.

W logach playera Q610 oba materiały KTL zmieniły się z URP/Lit na Kamion/World Surface. Powiązania 0/2 → 2/2. KtlCover.cs obsługuje wartość _GroundMasks obok słowa kluczowego PBR. WorldSurface.shader współdzieli profil 513 próbek, wagę sceny i projekcję detalu w metrach świata. KtlFactoryPlayTests.cs sprawdza oba warianty, oba kierunki, LOD i odtworzenie. Bez zmian geometrii, kolizji, aktywacji i danych. Bez pomiaru czasu GPU i jazdy.

|Widok|Mediana skoku RGB przed → po|Mediana lokalnego kontrastu przed → po|
|---|---|---|
|092-092 detail-1 clear|22,88 → 2,62|67,00 → 45,17|
|092-092 detail-1 overcast|26,55 → 2,15|37,00 → 12,67|
|090-108 clear|8,58 → 3,00|8,67 → 9,17|
|090-108 overcast|12,07 → 3,75|12,00 → 11,67|

measure.py, jednostki 8-bit sRGB. W 320 wierszach od y=360 lokalizacja największej różnicy przez 6 px w pobliżu przekątnej przed poprawką. Te same pozycje po. Średnia bezwzględnych różnic kanałów między średnimi pasów po 20 px odsuniętych o 24 px. Kontrast to rozstęp średniej RGB w oknie 45 px. Wybór okien WORKING_VALUE. To pomiar obrazu, bez bezpośredniego odczytu UV z GPU.

Skok materiału zniknął na zbliżeniach. Na [detail-1](crop.png) pozostała wąska ciemna linia, silniejsza w clear. Przyczyna geometryczna lub cień UNVERIFIED. Z góry nadal widoczne przejście pokrycia poza pasem mieszania. Nie potwierdzam pełnego zaniku szwu.

GIS 77/77 w budgets.txt. Na bazie bez Q5-20 PlayMode 0/1 przez nieczytelne UV tree_birch_0 (no-q520.xml). Po tymczasowej zamianie mesh.uv na HasVertexAttribute z Q5-20 wynik 1/1 w PlayMode.xml. Oba buildy korzystały z tej samej zamiany. Wycofano sondę i poprawkę zależności, przywrócono śledzone skutki Unity. Pozostawiono 26 nieśledzonych .meta. Bez scalenia i push.

Lider powinien zintegrować Q5-20, powtórzyć test i pełny przejazd seams, sprawdzić linię detail-1 w podglądzie głębi i cieni. Skrypty probe.py i lab.ps1 dokumentują próbę na bazie 3e33bf7237, probe.py zmienia lokalne pliki i nie jest przeznaczony do ponownego nakładania na zintegrowany KtlReview.
