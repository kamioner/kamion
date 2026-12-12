# Leńce · DO POPRAWY

ADR 0382. Gałąź odbior-bialystok-bacieczki-lence-s25. Odbiór techniczny pojedynczej sceny przeszedł. Odbiór jazdy przez granicę pozostaje otwarty.

## Blokady i decyzje integratora

1. [Testy](tests.txt) przed generacją dały 137/138. Uruchomiono test_budget_0221, test_typology_0238, test_world_v31, test_hero_bridge, test_seam_z, test_seams_0224 i test_route_connectivity. Jedyny błąd to test_base_m_is_the_measured_median. Dla 56 315 rekordów ze wszystkich regionów mediana 1,39 m różni się od BASE_M 1,50 m o 0,11 m przy wymaganiu poniżej 0,10 m. Lider powinien zweryfikować kalibrację na wspólnej bazie i powtórzyć test. Bez zmian w danych i progach.
2. codex-bialystok-integ2-s25 powinien zweryfikować wpisy region_menu, region_catalog, build_regions i tile_graph oraz przygotować łącznik od trasy Bacieczek Północ do w208195563. W route_links.bialystok-candidates.csv jest tylko kandydat S UNVERIFIED. Brak Leńc w route_links.yaml. Oba końce trasy Północy leżą na E. Po integracji przejechać w obie strony w playerze Win64 i sprawdzić koła naczepy na łuku 478–484 m (ryzyko z poprzedniego odbioru). Bez potwierdzenia HGV i bez zlecenia.
3. [Szew S](pair.md) przeszedł kontrolę offline, exit 0. Pięć dróg, jedna na trasie, zero FAIL i UWAGA. [Pary węzłów](seam.txt) mają zgodne E i wysokość terenu przy N=599295. Na E=773657,289 droga kontrolna ma po obu stronach 6,5 m w modelu. ADR 0382 podaje 6 m wg BDOT10k, zweryfikować szerokość przed korektą obu stron. Na w1450213836 generator wyrównuje przesunięcie 0,25 m na 25 m. Przejazd fizyczny i streaming UNVERIFIED. Nie sprawdzono E i N w grze.

## Generacja i Win64

Prywatny lab w artefaktach, 12 wejść sprawdzonych SHA. Brak lokalnego świata tego kafla przed próbą → 130 GLB łącznie z dalszym planem, 630 933 180 B. [Świat](world.txt) 384,1 s, 62 węzły, 64 krawędzie, trzy lane_blind_end poza trasą, zero na trasie. [Eksport](export.txt) zachował 543 m i 272 punkty. [Import](win64.txt) 64 fragmenty, korytarz 13, Low 73,9 MB, High 154,5 MB według importera. Brak opcjonalnego zdjęcia asphalt_detail_photo. Bez pomiaru FPS. Slot heavy zwolniony.

## Porównanie PC High 1280 × 720

![Referencja, clear, overcast przed](przed.png)
![Referencja, clear, overcast po](po.png)

Od góry 90, 271 i 452 m. Po lewej L24–L26, GUGiK / PZGiK, [manifest i licencja](../../research/refs-bialystok-bacieczki-lence/manifest.csv). Kadry lotnicze pokazują otoczenie kamer, perspektywy są różne. L24 obejmuje też sąsiednią krętą drogę, kamera patrzy wzdłuż prostej przy dolnej krawędzi. L25 potwierdza prostą między polami, w grze słabiej widać granice parcel. L26 pokazuje dwie odnogi na łuku, widoczne też w obu pogodach. R2-01 do R2-05 poza kaflem. Oświetlenie i oznakowanie w terenie UNVERIFIED.

Po 49 PNG na pogodę w każdym przebiegu. Bez zmian sceny i overrides, drugi przebieg sprawdza powtarzalność. Obejrzano zestawienia sześciu ujęć drogi. 6/6 identycznych, w całym zestawie [37/98 identycznych SHA256](images.txt). Największa [średnia bezwzględna różnica RGB](delta.txt) na obraz wyniosła 0,000334 w skali 0–255. Pełne PNG w przed/ i po/ w katalogu dowodów poza Git. Skrypty lab.ps1, unity.ps1 i qa.ps1 wymagają zajętego slotu heavy.
