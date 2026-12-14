# Pieczurki S25 — DO POPRAWY

Odbiór po scaleniu ffa1ada57. Świat i eksport gotowe lokalnie. Brak odbioru w Unity i playerze. Bez zmian geometrii, menu, katalogu i połączeń.

## Generacja i testy

- Przed wznowieniem brak GLB. Po build_world --context 64 fragmenty, 720 MiB High i 306 MiB Low. Brakujący Data/Admin uzupełniono z worktree. Ostatni krok wykonano osobno przez streetscape/far_field.py. [Log do przerwania](world2.log), [wynik otoczenia](far_field_qa.json), [eksport](export.log) 1636 punktów, 3272 m. Produkty pozostają w ignorowanym stage. Generator zmienił manifest przez junction w tym worktree. Przywrócono oryginał i odizolowano katalog. [Nowy manifest do oceny lidera](far-field.manifest.json) wyklucza 8491 zamiast 8388 budynków.
- [Przed](gis.txt) 282 PASS, 4 FAIL. [Po](retest.txt) 374 PASS, 6 FAIL w innym zakresie. Zielone budget_0221, typology_0238, world_v31, hero_bridge. Pozostały rozbieżność katalogu z produktami, przekroczenia dk8-wasilkow-02, dw671-jezewo-02 i dw678-01 oraz dwie kontrole DW678–Krywlany.
- [25 kadrów](frames.csv) z generatora. Maksimum High 3 357 014 przy limicie 3 600 000, Low 1 121 809 przy 1 550 000. To szacunki dla city_dense z ADR 0367. Brak pomiaru playera.
- [Import 1](import-first.log) i [błędy zapisu](write-error.txt). Po 29 minutach bez postępu zatrzymano własny proces. [Import 2](import.log) przez krótką ścieżkę również wyczerpał C: do 0 B przy zapisie PBR. Usunięto odtwarzalne pliki cache Library/Artifacts uszkodzonego importu. Po odzyskaniu miejsca pozostało 998 985 728 B. Brak renderów High clear/overcast przed i po.

## Co sprawdzić w scenie

[Kontrola dróg](road_consistency_qa.json) wykryła 23 przypadki. Cztery na trasie w lokalnych E,N w metrach względem kotwicy ADR 0367. Strzałka bez wyjazdu (-740.37, 91.71), końce pasów (-478.70, 87.02), (955.75, -551.15), (961.03, -553.38). Zweryfikować oznakowanie przy Sulika i wschodnim szwie przed zmianą overrides. [Odsłonięcia terenu](terrain_walls_qa.json) 0,250 m przy (-77.3, 512.8) i 0,241 m przy (-492.6, 92.3). [Log świata](world2.log) zgłasza też brak potwierdzenia wolnej przestrzeni kamery roundabout_01_above. Sprawdzić zapory po ResolveClosures.

## Szwy

[Pomiar grafów](seams.csv) przed i po scaleniu daje 35/35 zgodnych XY. Bagnówka 13, Pieczurki–Grabówka 5, Skorupy 7, wszędzie maks. |ΔZ| 0 m. Bojary 10 bez Z sąsiada. Start E (783115, 593655.288) ma obustronnie 163.94 m. Koniec W (781067, 594737.183) ma 143.11 m tylko po stronie Pieczurek. Brak aktywnego wpisu Pieczurek w route_links.json. Przejazd UNVERIFIED.

## Pary offline

Po lewej zdjęcia Rakoon CC0, po prawej wycinek ORTO 2024 GUGiK z osiami © OpenStreetMap contributors ODbL i przybliżonym miejscem zdjęcia. [Źródła](../../research/refs-bialystok-pieczurki/manifest.csv). Azymuty UNVERIFIED. Pary służą do przygotowania VQA.

**42 Pułku Piechoty, zachód** — przy szew_w_42pp sprawdzić zebrę, podwójną ciągłą i chodnik z płyt.

![P01](P01.png)

**Sulika** — przy sulika_komunalna porównać wyspę, sygnalizatory nad jezdnią i przejście. Zdjęcie z rejonu węzła.

![P23](P23.png)

**Południe** — w okolicy szew_s sprawdzić napis BUS na prawym pasie i przebieg drogi rowerowej.

![P30](P30.png)

## Następny krok

Lider powinien zapewnić miejsce na C: lub przenieść prywatny staging na pojemniejszy dysk. W tym worktree po zapewnieniu miejsca wykonać `pwsh artifacts/odbior-bialystok-pieczurki-s25/resume.ps1`. Skrypt zajmuje heavy i korzysta z istniejącego stage. Po imporcie obejrzeć siedem kamer w obu pogodach, zestawić ze zdjęciami i powtórzyć po poprawkach. Dla codex-bialystok-integ2-s25 pozostają weryfikacja katalogu i menu, uzupełnienie wysokości Bojar oraz przygotowanie route_links dla czterech granic i przejazd E–W w playerze przed udostępnieniem.
