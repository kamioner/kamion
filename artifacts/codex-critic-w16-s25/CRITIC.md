# Krytyka wizualna fali 16

**FAIL · 10 PASS, 2 FAIL.** W Mońkach po regeneracji pod ogrodzeniem pojawił się jasny pas trawy o ostrej, kanciastej granicy. Widać go zarówno w słońcu, jak i pod chmurami.

## Zakres

Obejrzano komplet 24 źródłowych ujęć w 12 planszach SBS oraz 18 par detali. Pięć kafli, sześć kamer, High clear i overcast. Źródła mają 1920 × 1080 px, pełne plansze 960 × 270 px, a wycinki do 960 px szerokości. Po lewej jest stan przed, po prawej stan po. Ocena według `docs/06_GRAFIKA_ANTI_AI_SLOP.md` i ADR 0005. PASS dotyczy widocznego zakresu kamery bez blokera P1. [Metoda renderu fali 16](../regen-wave-16-s25/README.md)

## Werdykt dla każdej klatki po zmianie

| Kafel / kamera | Pogoda | Wynik i obserwacja przed → po |
|---|---|---|
| `dk65-07 / drive-wood` | Clear | **PASS** · Wysokie, powtarzalne bordowe łodygi na prawym poboczu ustępują niższym, nieregularnym kępom w rowie. Linia brzegowa i krawędź asfaltu pozostają ciągłe. [SBS](sbs/dk65-07/High-clear/drive-wood.png) · [pobocze](detale/dk65-pobocze-clear.png) |
| `dk65-07 / drive-wood` | Overcast | **PASS** · Przy widocznych pniach i większych kępach brak prześwitu. Najbliższe rośliny wchodzą w skarpę rowu, kontakt pnia z podłożem jest subtelny. [SBS](sbs/dk65-07/High-overcast/drive-wood.png) · [pobocze](detale/dk65-pobocze-overcast.png) |
| `dk65-07 / owner02-seam-n-cab` | Clear | **PASS** · Pola i horyzont wyglądają zbliżenie. Ukośne przewody prowadzą do widocznych podpór. Na tej osi widać pola i daleki plan, więc jezdnia po obu stronach szwu jest poza oceną. [SBS](sbs/dk65-07/High-clear/owner02-seam-n-cab.png) |
| `dk65-07 / owner02-seam-n-cab` | Overcast | **PASS** · Ciemne przewody są czytelne na tle nieba. Najbliższy słup nie wykazuje prześwitu przy gruncie, a dalsze podstawy zlewają się z terenem. [SBS](sbs/dk65-07/High-overcast/owner02-seam-n-cab.png) · [przewody](detale/dk65-przewody-overcast.png) |
| `dw671-tykocin-03 / route-s2035` | Clear | **PASS** · Najbliższa latarnia ma czytelną stopę na chodniku i cień na jezdni. Brzoza po prawej wchodzi w zacienioną skarpę. Oznakowanie i krawężniki zachowują przebieg. [SBS](sbs/dw671-tykocin-03/High-clear/route-s2035.png) · [chodnik](detale/tykocin-chodnik-clear.png) |
| `dw671-tykocin-03 / route-s2035` | Overcast | **PASS** · Stopa latarni pozostaje widoczna. Znaki przy przejściu są w tych samych miejscach. Regularna kostka nadal układa się w pasma kontrastu w głębi kadru (P3). [SBS](sbs/dw671-tykocin-03/High-overcast/route-s2035.png) · [latarnia](detale/tykocin-latarnia-overcast.png) · [znaki](detale/tykocin-znaki-overcast.png) |
| `knyszyn-s / dk65-forest` | Clear | **PASS** · Zamiast rytmu wysokich kwitnących kęp widać większe odstępy i skupiska traw o różnych wysokościach. Linia krawędziowa pozostaje czytelna. [SBS](sbs/knyszyn-s/High-clear/dk65-forest.png) · [pobocze](detale/knyszyn-pobocze-clear.png) |
| `knyszyn-s / dk65-forest` | Overcast | **PASS** · Niższe kępy po prawej trzymają zagłębienie rowu. Na pierwszym planie brak czytelnego prześwitu pod roślinami. Pole w tle jest zbyt daleko na ocenę kukurydzy. [SBS](sbs/knyszyn-s/High-overcast/dk65-forest.png) · [pobocze](detale/knyszyn-pobocze-overcast.png) |
| `monki-e / route-s0146` | Clear | **FAIL** · Po prawej pod ceglanym cokołem dochodzi jasny klin trawy. Z lewej widać słabszy odpowiednik przy siatce. Najbliższy słup nadal dotyka gruntu, a jego cień pada ukośnie na jezdnię. [SBS](sbs/monki-e/High-clear/route-s0146.png) · [płot](detale/monki-ogrodzenie-clear.png) · [słup](detale/monki-slup-clear.png) |
| `monki-e / route-s0146` | Overcast | **FAIL** · Pas pod cokołem nadal mocno odcina się od otoczenia. Wokół słupa po lewej widać styk z gruntem, lecz tonalny podział pasa trawy osłabia kontakt zieleni z podłożem. [SBS](sbs/monki-e/High-overcast/route-s0146.png) · [płot](detale/monki-ogrodzenie-overcast.png) · [słup](detale/monki-slup-overcast.png) |
| `s8-01 / roundabout-01-above` | Clear | **PASS** · Przejście, trójkąty ustąpienia i znaki przy wlocie pozostają czytelne. Na zewnętrznej krawędzi bocznej ścieżki po prawej pojawia się ciemny rant (P2). [SBS](sbs/s8-01/High-clear/roundabout-01-above.png) · [rondo](detale/s8-rondo-clear.png) · [rant](detale/s8-lacznica-clear.png) |
| `s8-01 / roundabout-01-above` | Overcast | **PASS** · Rant jest słabszy, jego obrys nadal da się prześledzić. Korony i podstawy drzew w pasie nad rondem pozostają wizualnie stabilne, stopy dalszych znaków są za małe do odbioru. [SBS](sbs/s8-01/High-overcast/roundabout-01-above.png) · [rondo](detale/s8-rondo-overcast.png) · [rant](detale/s8-lacznica-overcast.png) · [drzewa](detale/s8-szereg-drzew-overcast.png) |

## P1–P3

1. **P1 · nowa regresja · Mońki, jasny klin przy ogrodzeniu.** Najsilniejszy tuż przed kamerą między prawym płotem i krawężnikiem. Średnia 8-bitowego RGB w próbce 20 × 20 px oryginału od (1580, 963), licząc od lewego górnego rogu, zmienia się z (82, 91, 59) na (153, 162, 105) w Clear i z (49, 57, 33) na (106, 116, 64) w Overcast. Granica pasa tworzy ostre załamania po obu stronach ulicy. Sprawdzić w generatorze maskę trawy, siatkę terenu i warstwę zacienienia przy ogrodzeniu. Przyczyna `UNVERIFIED`. Odbiór po ponownym renderze tej samej kamery w obu pogodach, gdy zniknie ostry jasny klin i cokół będzie osadzony tonalnie. [Prawy płot Clear](detale/monki-ogrodzenie-clear.png) · [prawy płot Overcast](detale/monki-ogrodzenie-overcast.png) · [lewa strona Overcast](detale/monki-slup-overcast.png)
2. **P2 · nowa regresja · S8, styk ścieżki z gruntem.** Po prawej od ronda, na zewnętrznym łuku bocznej ścieżki z linią przerywaną, po zmianie widać cienką ciemną krawędź, wyraźniejszą w słońcu. Sprawdzić styk siatek chodnika i terenu z wysokości kierowcy. Wysokość rantu, ewentualny prześwit i przyczyna `UNVERIFIED`. [Clear](detale/s8-lacznica-clear.png) · [Overcast](detale/s8-lacznica-overcast.png)
3. **P3 · zastane · DW671, rytm kostki.** Jasne prostokąty i kontrastowe fugi na prawym chodniku układają się w ruszt, szczególnie w dalszej części. Sprawdzić na przejeździe filtrowanie mipmap i kontrast fug. Migotanie `UNVERIFIED`. [Clear](detale/tykocin-chodnik-clear.png) · [Overcast](detale/tykocin-chodnik-overcast.png)

## Granice odbioru

- Render pojedynczego kafla z `-Neighbours none`. Szlabany w Mońkach i w kadrze DW671 stoją w tym samym miejscu w obu fazach. Stan przejezdnego szwu w playerze `UNVERIFIED` (ADR 0353). Oddzielny audyt fali wykazuje 0 FAIL, 1 UWAGA i 96 przejść szerokości. [Audyt szwów](../regen-wave-16-s25/seams_after.md)
- Jasnopomarańczowy berberys Industrial C, brzeg łanu kukurydzy w Knyszynie, latarnie i bruk Rynku w Tykocinie oraz konkretna sosna z `drive-kozince` pozostają `UNVERIFIED`. W tych kamerach brak zbliżeń pozwalających rozpoznać te miejsca i instancje. Zielone żywopłoty w Mońkach nie pokazują pomarańczowej poświaty z fali 15. [Krytyka fali 15](../codex-critic-wave15-s25/CRITIC.md)
- Ruch kamery, migotanie materiałów, z-fighting i progi LOD są `UNVERIFIED`. Sprawdzono statyczne krawędzie i materiały oraz widoczne podstawy obiektów. Brak wyraźnie wiszących drzew i słupów w ocenianych obszarach.
