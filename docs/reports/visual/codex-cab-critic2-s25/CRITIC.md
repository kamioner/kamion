# Ponowny odbiór wizualny kabiny i zestawu TRAKT po integracji 29.11

**PASS w DrivingLab dla odbieranych poprawek.** Pięć usterek z poprzedniego odbioru zamknięto w ujęciach kontrolnych i właściwych testach PlayMode. Cofanie nocą w samodzielnym playerze pozostaje `UNVERIFIED`.

## Warunki i porównanie

Gałąź `codex-cab-critic2-s25` na `1cee5dfd5`, zgodna z lokalnym `main` w chwili startu. W tym worktree uruchomiono oba generatory prefabów z aktualnych źródeł. Unity 6000.3.28f1, Win64, DrivingLab, `URP_PC_High`, 1920 × 1080, MSAA 4×, skala renderu 1,0. Użyto standardowego runnera po integracji i zapisanej sceny.

Stan przed to [poprzedni odbiór](../codex-cab-critic-s25/CRITIC.md), jego kadry `coupled/` dla obrazu sprzęgniętego zestawu i `after/clear/truck-34.png` dla błędnego startu. Obejrzano 37 nowych PNG w rozdzielczości 1920 × 1080. Obejmują 35 kadrów z dokładnie tej samej matrycy i dwie próbki klaksonu przy 70° w osobnych przebiegach. Kryteria określają `docs/06` i ADR 0294, 0340, 0341, 0355. [Indeks PNG z SHA-256](../../../../artifacts/codex-cab-critic2-s25/png-sha256.tsv) · [Porównania](../../../../artifacts/codex-cab-critic2-s25/porownania/)

## Poprzednie usterki

| Usterka | Decyzja | Obserwacja |
|---|---|---|
| P1 · Start po świeżej generacji | **Zamknięty w Visual QA i PlayMode** | Po imporcie referencja ciągnika w zapisanej scenie nadal jest pusta. Standardowy runner odnajduje oba pojazdy i przesuwa ciągnik z `z = 0` na `z = −180,000 m`, więc kamery dostają pełny zestaw. Test pierwszego ładowania przed krokiem fizyki odczytał sprzęgnięty TRAKT w (0; −0,019; −180,000) m i naczepę w (0; −0,023; −179,316) m. Surowy widok sceny przed uruchomieniem nadal pokazuje poprzedni rozjazd. [Kadr](../../../../artifacts/codex-cab-critic2-s25/porownania/spawn.png) · [Log](../../../../artifacts/codex-cab-critic2-s25/qa-log.txt) |
| P1 · Styk tylnych opon naczepy | **Zamknięty wizualnie** | W overcast cień dochodzi do wszystkich trzech widocznych opon i osadza zespół osi na asfalcie. W clear dodatkowe przyciemnienie skupia się pod naczepą i składa się z cieniem kierunkowym. Przy ostatniej osi średnia kodowa jasność asfaltu na skali 0–1 spadła z 0,247 do 0,139 w overcast i z 0,273 do 0,231 w clear. Próbka kontrolna dalej od osi zachowała wartość w obu pogodach. Naczepa ma 21 trafień w grunt i 39 wierzchołków cienia, poprzednio bez castera. [Overcast](../../../../artifacts/codex-cab-critic2-s25/porownania/styk-overcast.png) · [Clear](../../../../artifacts/codex-cab-critic2-s25/porownania/styk-clear.png) |
| P1 · Jasny nocny nalot na lusterkach | **Zamknięty wizualnie** | O zmierzchu w klasie II widać bok naczepy i horyzont, a w klasie IV linie placu bez dominującej faktury osadu. Nocą jasne obwódki kropli i smugi ustępują ciemnemu odbiciu po obu stronach. Na krawędzi słupka naczepy w lewej klasie II kontrast Michelsona wzrósł z 6,36% do 14,07%. Bezwzględna różnica liniowej luminancji spadła z 0,001643 do 0,000405. Na nieoświetlonym placu obrys jest słaby także przy wymuszeniu mijania, a linie w dolnych szkłach widać w powiększeniu. [Zmierzch](../../../../artifacts/codex-cab-critic2-s25/porownania/lustra-dusk-L.png) · [Noc](../../../../artifacts/codex-cab-critic2-s25/porownania/lustra-night-P.png) · [Noc z mijania](../../../../artifacts/codex-cab-critic2-s25/porownania/lustra-night-headlamps-L.png) |
| P2 · Ukośne smugi na osłonach ciągnika | **Zamknięty wizualnie** | Środek przedniego panelu jest spokojniejszy. Drobny osad zostaje przy dolnej krawędzi i przetłoczeniu, a gumę, felgę i stopnie nadal łatwo odróżnić. Próbka środka panelu zmieniła się z 0,575 do 0,601 w clear i z 0,481 do 0,512 w overcast. [Clear](../../../../artifacts/codex-cab-critic2-s25/porownania/oslony-clear.png) · [Overcast](../../../../artifacts/codex-cab-critic2-s25/porownania/oslony-overcast.png) |
| P3 · Płaski stan spoczynkowy klaksonu | **Zamknięty wizualnie i w PlayMode** | Cienka obwódka odcina klikalne pole od deski. Przy wciśnięciu lico jaśnieje z RGB (17, 24, 25) do (53, 56, 64) w próbce piksela (630, 1021), a napis zostaje czytelny. W PlayMode sygnał audio odpowiada na naciśnięcie HUD i zwolnienie, przy 0 B GC w 300 aktualizacjach. [Przed i po](../../../../artifacts/codex-cab-critic2-s25/porownania/klakson-detal.png) · [Spoczynek i wciśnięcie](../../../../artifacts/codex-cab-critic2-s25/porownania/klakson-stan-detal.png) |

## Przegląd regresji

W porównanych ujęciach nie wykryto nowych regresji.

- W świetle dziennym cztery szkła zachowują widok placu. Największa zmiana ich średniej jasności kodowej w clear i overcast wyniosła 0,000870 na skali 0–1. W klasie II widać bok naczepy, w klasie IV asfalt i linie przy zestawie. [Pomiary obszarów](../../../../artifacts/codex-cab-critic2-s25/pomiary-obrazu.tsv) · [Clear 70°](../../../../artifacts/codex-cab-critic2-s25/porownania/clear--cab-view-b-fov70-hud.png)
- Przy 55° dolna część deski wypada z kadru, przy 70° zestaw wskaźników mieści się w obręczy, a przy 75° wchodzi górny frit szyby. Pasek prędkości jest widoczny w pościgu. Brak regresji w trzech osiach zewnętrznych: przód ¾, pełny bok i tył ¾. [Kabina 55°](../../../../artifacts/codex-cab-critic2-s25/porownania/overcast--cab-view-0-fov55-hud.png) · [Kabina 75°](../../../../artifacts/codex-cab-critic2-s25/porownania/overcast--cab-view-c-fov75-hud.png) · [Pościg](../../../../artifacts/codex-cab-critic2-s25/porownania/clear--chase-hud.png) · [Przód](../../../../artifacts/codex-cab-critic2-s25/porownania/clear--truck-34.png) · [Bok](../../../../artifacts/codex-cab-critic2-s25/porownania/overcast--lab-combo-side.png) · [Tył](../../../../artifacts/codex-cab-critic2-s25/porownania/overcast--trailer-34.png)
- Deszcz odtworzono warstwą `rq_wet=1`. Oba pióra mają właściwe pozycje w próbkach 0, 0,25, 0,50 i 0,75. Linie placu pozostają czytelne, a widok diagnostyczny pokazuje dwa sektory oczyszczenia. [Fazy](../../../../artifacts/codex-cab-critic2-s25/porownania/galeria-wet-parked.png) · [Maska](../../../../artifacts/codex-cab-critic2-s25/porownania/wycieraczki-maska.png)

## Liczby i odtworzenie

W 22 parach clear i overcast identyczne pozostały estymacje CPU `trisExact` i `drawsEst` przed SRP batchingiem. W overcast kabina 70° ma 177 791 trójkątów i 236 wywołań, bok zestawu 234 900 i 117, tył ¾ 301 711 i 315. Logi generatorów potwierdzają 106 269 / 42 750 / 17 991 trójkątów zewnętrza ciągnika oraz 88 847 / 24 344 / 7 825 trójkątów naczepy dla LOD0/1/2, tak jak w poprzednim odbiorze. Estymacje sceny i licznik geometrii castera opisują różne pomiary. [Statystyki kadrów](../../../../artifacts/codex-cab-critic2-s25/stats-przed-po.tsv) · [Log QA](../../../../artifacts/codex-cab-critic2-s25/qa-log.txt)

Cztery wymagane bramki GIS przeszły **62/62**. PlayMode Win64 **10/10**. [GIS](../../../../artifacts/codex-cab-critic2-s25/gis.txt) · [PlayMode](../../../../artifacts/codex-cab-critic2-s25/playmode.txt)

Odtworzenie z katalogu worktree

```powershell
pwsh -File artifacts/codex-cab-critic2-s25/run-qa.ps1 generate
pwsh -File artifacts/codex-cab-critic2-s25/run-qa.ps1 renders
pwsh -File artifacts/codex-cab-critic2-s25/run-qa.ps1 horn-idle
pwsh -File artifacts/codex-cab-critic2-s25/run-qa.ps1 tests
pwsh -File artifacts/codex-cab-critic2-s25/compare.ps1
pwsh -File artifacts/codex-cab-critic2-s25/measure.ps1
```

Następny krok dla lidera to odbiór nocnego cofania za zestawem względem oświetlonego i nieoświetlonego punktu w playerze #11. Koszt GPU w playerze i zachowanie kontaktu na nierównościach pozostają `UNVERIFIED`.
