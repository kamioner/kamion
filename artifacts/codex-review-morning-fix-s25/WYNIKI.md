# Poprawki po przeglądzie porannym z 30.11

Gałąź `codex-review-morning-fix-s25`, baza `f15e60b6e`. Cztery poprawki gotowe w kodzie. Odbiór sceny C i pełnego reimportu pozostaje `UNVERIFIED`.

| Zgłoszenie | Wynik przed i po | Zmienione pliki |
|---|---|---|
| P1 · Miejsce przy wznowieniu | W fixture dwóch kolejek przy 50 GiB wolnego próg spadł z 66 do 46 GiB. Obie bramki startowe weryfikują rewizję i seed, odliczają pasujące checkouty i pomijają ich junctiony. Nowy staging ma osobny budżet `WORKING_VALUE` (2 GiB plus dwukrotność bajtów źródłowych bibliotek propsów i znaków). | `reimport-all.ps1`, `reimport-worktrees.ps1`, `reimport-worker.ps1` |
| P1 · Hash wiaduktu | W scaleniu `7dcba2cd9` wysokości `zc/zl/zr` jednej stacji zmieniły się z 139,668 do 139,667 m. Commit fali pominął przebudowane meta. SHA specyfikacji `8f498313…` jest już zgodny z meta i zapisanym QA. GLB zachował SHA `207029be…` i LOD 11 952 / 5 100 / 1 568 trójkątów. Zapis i checkout JSON mają LF, a hash porównuje treść po parsowaniu. | `.gitattributes`, `viaduct_biezenstwa_meta.json`, `hero_bridge.py`, `make_viaduct.py`, `commit.ps1`, `test_hero_bridge.py` |
| P2 · Szczelina pod DDR | Na przekroju syntetycznym stopa względem gruntu zmieniła się z +0,460 m na −0,060 m, przy 12 trójkątach lica w obu przebiegach. Generator uwzględnia przecięcia z siatką i obiema przekątnymi terenu Fine. Obniżenie może zagłębić całą stopę odcinka, gdy najgłębszy punkt wypada pośrodku. | `paved.py`, `chunks.py`, `test_pavements_0237.py`, ADR 0033 |
| P2 · Miejsce na publikację | Fixture z 41 GiB wolnego i 2 GiB na kopie przechodził starą bramkę z progiem 40 GiB. Teraz cały zestaw wymaga 42 GiB przed pierwszym zapisem. Budżet obejmuje pełne kopie zmienionych wyników i brakujące nadrzędne `.meta`. | `reimport-all.ps1`, `reimport-files.ps1` |

Testy i opis przebiegu reimportu uzupełniono w `test-reimport-worktrees.ps1` i `README.md`. Historyczne `repro-reimport.ps1` odtwarza skrypt z rewizji przeglądu. Przebieg prac jest w `STATUS.md`.

Cztery bramki budżetowe przeszły 63/63 wobec 61/62 w przeglądzie. Siedem plików GIS dało 112 PASS i 1 FAIL w 72,18 s. Jedyny błąd to `test_no_vertical_terrain_walls` na zapisanym raporcie C. Nawierzchnie przeszły 47/47, fixture PowerShell 27/27.

Dowody obejmują [pomiar DDR](ddr-przed-po.txt), [obejrzany przekrój PNG](ddr-przekroj-przed-po.png), [repro starego reimportu](reimport-przed.txt), [27 sprawdzeń PowerShell](reimport-fixture.txt), [historię hashy](viaduct-history.txt) i [log GIS](pytest-gis.txt). Obejrzano też archiwalne High clear i overcast dla `stretch-04` i `g3a-rondo-bie-approach`. Kadry te pochodzą z przeglądu fali 18.

Unity, build świata, reimport i świeże Visual QA pominięto zgodnie z ograniczeniem zadania. Raport terenu C nadal opisuje 191 punktów sprzed poprawki, w tym 114 `skirt:verge_grass` i 76 `steep_grass:verge_grass`. Do potwierdzenia pozostają aktualny ratchet, miejsca występowania szczelin w scenie i rzeczywisty szczyt użycia dysku przy reimporcie.

**Następny krok lidera.** Po zakończeniu builda #11 wykonać pomiar przed i po na kaflu C w worktree integracyjnym. Zająć `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner codex-review-morning-fix-s25`, zarejestrować baseline High clear/overcast, zintegrować poprawki i uruchomić `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/roads/build_world.py --region bialystok-industrial-c` oraz `pwsh scripts/import-region.ps1 -Region bialystok-industrial-c -BuildTarget Win64`. Dla obu faz użyć `pwsh scripts/visual-qa.ps1 -Scene WorldC_High -BuildTarget Win64 -Tier High -Lighting <clear|overcast> -Cameras stretch-04,g3a-rondo-bie-approach -OutputDir <katalog-fazy>` i obejrzeć PNG. Zwolnić slot przez `-Release -Pool heavy -Owner codex-review-morning-fix-s25` i powtórzyć `tests/gis/test_terrain_walls.py`.
