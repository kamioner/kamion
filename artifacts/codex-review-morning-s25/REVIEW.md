# Przegląd scaleń z 30 listopada 2026

Stan kodu `ee4fb1023`. Pierwszy rodzic `main` od 00:00 czasu lokalnego zawierał `9b600f672` (NaN DDR), `7dcba2cd9` (wyniki fali 18), `ddd4637d5` (limit skarpy DDR, QA terenu, test map aut) oraz `1c4ef3449` (reimport). Przegląd objął wskazane zmiany kodu i zgodność wersjonowanych wyników fali z testami budżetowymi.

## P1 · Kontrola miejsca może zablokować wznowienie zachowanego reimportu

[reimport-all.ps1:25](artifacts/regen-wave-18-s25/reimport-all.ps1#L25), [reimport-all.ps1:31](artifacts/regen-wave-18-s25/reimport-all.ps1#L31), [reimport-all.ps1:151](artifacts/regen-wave-18-s25/reimport-all.ps1#L151), [reimport-all.ps1:188](artifacts/regen-wave-18-s25/reimport-all.ps1#L188). Scalenie `1c4ef3449`.

Zwykły błąd robotnika kończy jego skrypt i zwalnia blokady przez `finally`. Koordynator czeka na pozostałe kolejki, a przy błędzie lub przerwaniu publikacji zostawia checkouty do wznowienia. Sprzątanie checkoutów działa po sukcesie bieżącego planu, domyślnie. README każe wznowić na tym samym HEAD z tą samą liczbą kolejek. Tymczasem obie początkowe bramki żądają pełnych budżetów wszystkich robotników, gdy istniejące checkouty już obniżyły wolne miejsce. Odliczanie na linii 137 zaczyna się dopiero po przejściu tych bramek. Zmiana podziału lub seeda tworzy kolejne checkouty i nawet po sukcesie sprzątanie obejmuje tylko nowy plan.

Reprodukcja bez Unity: `pwsh -NoProfile -File artifacts/codex-review-morning-s25/repro-reimport.ps1`. Model dwóch kolejek z budżetem 13 GiB każda startuje przy 70 GiB wolnego. Po błędzie zostają dwa checkouty po 10 GiB i 50 GiB wolnego. Wznowienie żąda 66 GiB i odpada. Z tymi samymi checkoutami zweryfikowanymi przed bramką potrzebowałoby jeszcze 46 GiB. [Wynik fixture](artifacts/codex-review-morning-s25/repro-reimport.txt)

## P1 · Specyfikacja wiaduktu Bieżeństwa rozjechała się z metadanymi modelu

[viaduct_biezenstwa.spec.json:592](Data/Regions/bialystok-industrial-c/generated/landmarks/viaduct_biezenstwa.spec.json#L592), [viaduct_biezenstwa_meta.json:117](art-source/world/landmarks/viaduct_biezenstwa/viaduct_biezenstwa_meta.json#L117), [test_hero_bridge.py:49](tests/gis/test_hero_bridge.py#L49). Scalenie `7dcba2cd9`.

W jednej stacji `zc`, `zl` i `zr` zmieniły się z 139,668 na 139,667 m. Wersjonowany model nadal deklaruje hash poprzedniej specyfikacji. To łamie bramkę `test_asset_matches_spec`. Przy kolejnej regeneracji z taką specyfikacją loader uzna asset za nieaktualny. Jeżeli Blender będzie niedostępny lub jego przebieg nie da zgodnego modelu, generator może pozostawić wariant generyczny. Wygląd już zaimportowanej sceny pozostaje `UNVERIFIED`. [Walidacja generatora](tools/worldgen/streetscape/hero_bridge.py#L345)

Reprodukcja: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-review-morning-s25/repro-viaduct.py`. Hash specyfikacji i meta są zgodne na `7dcba2cd9^1` (`5abc8899…`). Od `7dcba2cd9` spec ma hash `8f498313…`, a meta nadal `5abc8899…`. [Porównanie obiektów Git](artifacts/codex-review-morning-s25/repro-viaduct.txt)

## P2 · Pod licem DDR może zostać otwór pomiędzy stacjami

[paved.py:575](tools/worldgen/streetscape/paved.py#L575), [paved.py:585](tools/worldgen/streetscape/paved.py#L585), [paved.py:677](tools/worldgen/streetscape/paved.py#L677), [conform.py:383](tools/worldgen/terrain_mesh/conform.py#L383). Scalenie `ddd4637d5`.

Uproszczenie krawędzi opiera się na przebiegu i niwelecie DDR. Pozostawia długi prosty odcinek, choć pod nim teren może opaść. Stopę lica kod wyznacza z próbek gruntu tylko w końcowych stacjach, więc jej dolna krawędź przebiega po prostej nad zagłębieniem. Zapas 0,06 m tego nie pokrywa. QA `cycle_retaining` liczy trójkąty i maksymalną rozpiętość wysokości, bez pomiaru styku stopy z gruntem. Test równoległego sąsiada korzysta z płaskiego terenu.

Reprodukcja: `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd artifacts/codex-review-morning-s25/repro-ddr.py`. Płaska DDR i równoległy sąsiad wymuszają lico. Na siatce z zagłębieniem przy x=8 m produkcyjne `_edges` wyprowadza lico między x=4 a x=12 m. W środku spód lica jest na 0,660 m, a grunt na 0,200 m. Otwór ma 0,460 m. Występowanie na konkretnym kaflu pozostaje `UNVERIFIED`. [Przekrój liczbowy](artifacts/codex-review-morning-s25/repro-ddr.txt)

## P2 · Budżet miejsca pomija koszt publikacji

[reimport-worktrees.ps1:27](artifacts/regen-wave-18-s25/reimport-worktrees.ps1#L27), [reimport-all.ps1:170](artifacts/regen-wave-18-s25/reimport-all.ps1#L170), [reimport-files.ps1:108](artifacts/regen-wave-18-s25/reimport-files.ps1#L108). Scalenie `1c4ef3449`.

Plan szacuje checkouty i ich wyniki jako `WORKING_VALUE`. Na etapie publikacji wszystkie checkouty nadal zajmują dysk. Publikacja kopiuje pliki do docelowego Assets, a ewentualne stare pliki przenosi do kwarantanny na tym samym woluminie. Bramka dopuszcza publikację przy co najmniej 40 GiB wolnego, z kosztem kolejnego zapisu równym zero. Przy nowym kaflu lub wzroście istniejącego wyniku może zejść poniżej rezerwy, a następna bramka zatrzyma już częściowo opublikowany przebieg. Plan nie ma też oddzielnej pozycji na wspólny staging biblioteki. Rzeczywisty szczyt dyskowy na pełnym reimporcie pozostaje `UNVERIFIED`.

Reprodukcja: `pwsh -NoProfile -File artifacts/codex-review-morning-s25/repro-reimport.ps1`. Przy 41 GiB wolnego bramka przechodzi. Symulowany dodatkowy zapis 2 GiB pozostawia 39 GiB, więc następna publikacja jest blokowana. Fixture odtwarza warunek programu bez zapisu dużych plików. [Wynik fixture](artifacts/codex-review-morning-s25/repro-reimport.txt)

## Przekazanie

Najpierw odtworzyć zieloną bramkę wiaduktu. Dla reimportu objąć testem błąd robotnika, ponowienie z zachowanymi checkoutami i szczyt miejsca przy publikacji. Dla DDR zweryfikować numerycznie odcinek z zagłębieniem oraz obejrzeć High clear i overcast po kolejnej autoryzowanej regeneracji. Przegląd był statyczny z reprodukcjami Python/PowerShell.

## Wynik testów

`wgpy.cmd -m pytest -q -p no:cacheprovider` dla `test_budget_0221.py`, `test_typology_0238.py`, `test_world_v31.py`, `test_hero_bridge.py`, `test_pavements_0237.py`, `test_terrain_walls.py` i `test_car_map_fields.py` pod `tests/gis/` zakończył się wynikiem **105 PASS / 2 FAIL** w 161,32 s. Cztery obowiązkowe pliki dały **61 PASS / 1 FAIL**. Oprócz hasha wiaduktu pada `test_no_vertical_terrain_walls`, który czyta zapisany raport kafla C. Przed falą 18 raport zawierał 2 punkty (maks. 0,313 m). Od `7dcba2cd9` zawiera 191 punktów (maks. 2,161 m), w tym 114 `skirt:verge_grass` i 76 `steep_grass:verge_grass`. Ten plik pozostał identyczny po `ddd4637d5` i nie zawiera `cycle_retaining`. Wynik testu opisuje zapisane dane sprzed limitu. Wynik nowej regeneracji pozostaje `UNVERIFIED`. [Zapis weryfikacji](artifacts/codex-review-morning-s25/pytest-gis.txt)
