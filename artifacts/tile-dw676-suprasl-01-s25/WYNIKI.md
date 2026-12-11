# DW676 Supraśl 01 — przekazanie kafla

Gałąź `tile-dw676-suprasl-01-s25`, baza `adaa15fb6`, ADR 0383. Pole `(1,1)` w siatce 2048 m. EPSG:2180 bbox `[779019, 597247, 781067, 599295]`. Powiaty 2061 i 2002. Pokrycie PRG miasta z planu 2,319379 km² w obrębie pola 4,194304 km².

## Dane i pomiary

| Miara | Przed | Po |
|---|---:|---:|
| Wysokość kotwicy `[780043, 598271]`, PL-EVRF2007-NH | brak | 143,09 m |
| Graf dróg | brak | 217 węzłów, 220 krawędzi |
| Budynki | brak | 584 |
| ORTO | brak | RGB 8192², 17 485 536 B, 0 brakujących pikseli |
| NMT | brak | 2049², 8 396 802 B, 0 brakujących węzłów |
| Krawędzie grafu dochodzące do szwów | brak | 18 S, 12 E, 2 N, 1 W |
| Chunki High i Low | 0 + 0 | 64 + 64, 557 471 552 B High i 239 464 164 B Low |
| Całe prywatne `derived` pola | 0 B | 911 918 718 B |

Staging obejmował 15 plików, 617 165 705 B. Zgodność SHA i rozmiarów zweryfikowano przed przygotowaniem oraz po kopiowaniu. `build_region --offline-index` 160,38 s. Suma SHA-256 heightmapy `08569622500506f2a6aac47d4fc22fc458ddcb92460d21acf55571d9084992ca`. Suma rastra `b6ad22b63e582db4027ae0685032b0b784a8f400ca8b7562abd5428b7101636a`. [Preflight](stage-check.txt), [staging](stage.txt), [log regionu](build_region.log), [weryfikacja metadanych i SHA](pomiar-regionu.json).

NMT 2025 z czterech zatwierdzonych arkuszy dla pola i marginesu. Na szwie z Wygodą maks. |ΔZ| 0,702 mm, z `dk8-wasilkow-01` 0,855 mm. Sprawdzono po 2049 próbek z heightmap sąsiadów po potwierdzeniu ich SHA względem wersji worktree. Na wschodzie plan 02 używa dwóch wspólnych arkuszy NMT o identycznych SHA. Gotowy produkt 02 potrzebny do końcowego pomiaru E. Na W rejestrowane jest jedno przecięcie Nadawki `207984398` na `[779019, 599109.695]`. [Pomiary NMT](szwy-nmt.json).

Build świata pod slotem heavy zakończył się kodem 0 po 1638,98 s. KRTG v2 ma 20 037 B i uwzględnia trzy relacje zakazów skrętu. Far field ma 89 782 trójkąty High i 11 184 Low. Najcięższy kadr z estymatora generatora to `dw676_do_wygody`, 606 746 High i 227 603 Low. To estymacja geometrii bez pomiaru gracza Win64. [Log świata](build_world.log), [czas](build_world-time.txt).

## Raginisa, ronda i plac

Jezdnia S → E idzie po `1225165147` i `1328547583`, a jezdnia E → S po `249686131`. Każda ma dwa pasy w OSM. Graf przypisał 7,0 m szerokości z BDOT10k i 50 km/h z OSM. Trasa 01 jest tranzytowa z `no_standalone_start`. [Zestawienie przy szwie](szwy-raginisa-osm-orto.png), [aktualny odczyt OSM](osm-online.json), [przebudowa Raginisa — miasto](https://www.bialystok.pl/pl/aktualnosci/przebudowa-ulicy-raginisa-zakonczona.html).

Rondo przy szwie jest rozbite w PBF na `1316349874`, `1324881300`, `1324881301`, `1324881305`. Oś najbliższego segmentu jest 13,337 m za E. Way `513377576` należy do dalszego ronda, 403,192 m za E. Obydwa są w kaflu 02. Obejrzano ortofoto i nałożenie OSM, w tym widoczną wyspę dalszego ronda. Przy bliższym rondzie przypięte ortofoto pokazuje układ sprzed jego budowy. Legalność manewrów i przejazd zestawu po obu rondach pozostają `UNVERIFIED`. [Rondo 513377576](rondo-osm-orto.png), [szew z bliższym rondem](szwy-raginisa-osm-orto.png), [wykaz tonażu PZDW](https://www.pzdw.bialystok.pl/?page_id=38).

Plac `236399421` obejmuje 186 941,19 m² w polu. Obejrzane ortofoto pokazuje zabudowę i place manewrowe. Graf oraz odczyt API OSM z 11.12.2026 oznaczają drogi `229271472`, `229271473`, `229271474` i `275335220` jako prywatne. Nie zatwierdzono żadnego wjazdu ani oferty. Wybór bramy, uprawnienie do wjazdu, wysokość, masa i promień skrętu konkretnego zestawu pozostają `UNVERIFIED`. [Plac](plac-osm-orto.png), [tagi OSM](osm-online.json).

## Odtworzenie

```powershell
$rid = 'dw676-suprasl-01'
$owner = 'tile-dw676-suprasl-01-s25'
$wg = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
$root = git rev-parse --show-toplevel
pwsh -NoProfile -File artifacts/codex-bialystok-prep-s25/stage-tile.ps1 -Region $rid -Root $root -CheckOnly
pwsh -NoProfile -File artifacts/codex-bialystok-prep-s25/stage-tile.ps1 -Region $rid -Root $root -Plan Data/Plans/d67-etap4
$env:KAMION_OFFLINE = '1'
& $wg -B tools/worldgen/wave_inputs.py Data/Plans/d67-etap4 --tiles $rid --write
& $wg -B tools/worldgen/build_region.py --region $rid --offline-index
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
try {
    & $wg -u -B tools/worldgen/roads/build_world.py --region $rid --check-route
    if ($LASTEXITCODE) { throw 'Błąd kontroli trasy' }
    & $wg -u -B tools/worldgen/roads/build_world.py --region $rid --context --refresh-restrictions
    if ($LASTEXITCODE) { throw 'Błąd eksportu świata' }
} finally {
    pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner
}
pwsh -NoProfile -File artifacts/dw676-suprasl-01/qa-offline.ps1
```

Wyniki offline należą do prywatnego `Data/raw/derived/dw676-suprasl-01/` w fizycznym worktree `E:/kamion-wt/tile-dw676-suprasl-01-s25`. Po przejęciu zapisać ten katalog przed usunięciem worktree. Używać `region.yaml` i manifestów z tej samej rewizji.

## Odbiór offline po scaleniu main 9eadcb402, 12.12.2026

**Warunkowy.** Eksport i kontrola trasy przeszły. Integracja, szwy i Win64 pozostają otwarte. [Komendy, czasy i kody wyjścia](qa-komendy.txt). Slot heavy zwolniony. Zmiany obejmują Data/Regions/dw676-suprasl-01 (wejścia, graf, teren, ortho, budynki, generated, trasa), cztery manifesty źródeł, KRTG z meta, ADR 0383, STATUS i dowody. Pełny wykaz w pliki.txt.

- Od braku trasy do 39 punktów i 77,98 m na S → E. Powrót E → S zmierzony osobno na 102,167 m. Zero kolizji i przeszkód wizualnych w obu kierunkach. Żadna z trzech restrykcji nie dotyczy badanych ways DW676. Zweryfikowano SHA dla 64 kompletów High, Low i instancji (33 424 691 B instancji). [Pomiar](pomiar-eksportu.json).
- Pomiar własny zwrócił 1 przez trzy próbki bez nawierzchni na S → E. [Ślad](trace.log) potwierdza wyjście poza kwadrat ±1024 m o 1,536 i 0,221 m na S oraz 1,252 m na E. Wewnątrz pola zero braków. Powrót zero braków. Na porównaniu topview-przeglad/dw676-szew-s-e.jpg widać dwie rozdzielone jezdnie GLB i starszą geometrię na ortofoto. Nie skracano trasy.
- [S](seam-bialystok-wygoda.md) ma 18 dróg. Oba FAIL dotyczą Krzywoustego 264218019 poza trasą. Lewa krawędź asfaltu 3,75 wobec 4,25 m, krawężnik wobec pasa dzielącego wiejskiego. Uzgodnić profil z Wygodą przed regeneracją. [W](seam-dk8-wasilkow-01.md) ma jedną drogę bez FAIL. [Kontrola końców](edge-closures.log) zgłosiła dwie pary przed ResolveClosures, do kontroli po imporcie.
- Ponowne seam_z nie znalazło prywatnych GLB sąsiadów. Wcześniejsze pomiary z WIP opierają się na 128 zgodnych SHA (archiwalne-glb-szwy.csv). W PASS z ΔZ 0. S 14 PASS i 4 UNVERIFIED na 264218019, 231618930, 249686131 i 1225165147 (seam-z-wygoda-wszystkie.log). Dla Raginisa przekroje łącznej nawierzchni S nie wykazały luk (pomiar-pokrycia-szwu.log). Na E lokalnie brak grafu i świata 02. Ponowić pomiar po integracji.
- [Budżety](pytest-budzety.log) 75 PASS, 0 FAIL, 2 SKIP przez brak bazowych instancji lasu i chunków mostu. Powtórzyć z pełnym cache. Zero przekroczeń nawet dolnych progów estymatora 400 tys. Low i 1,5 mln High (WORKING_VALUE).
- [Dodatkowe GIS](pytest-gis.log) 411 PASS, 4 FAIL. Dwa testy katalogu wymagają wpisu dla nowej trasy 01. Pozostałe wskazują nieaktualny tile_graph i dodatkowego sąsiada dw678-01 SW w teście nieprzylegania. Pełnej baterii GIS nie uruchomiono ze względu na zapis produktów innych regionów poza dozwolonym zakresem.

## Dla lidera

Zabezpieczyć prywatne derived przed usunięciem worktree. Po scaleniu dodać etykietę DW676 Supraśl 01 w region_catalog, uwzględnić tranzyt bez samodzielnego startu w region_menu i build_regions, połączyć Wygoda ↔ 01 ↔ 02 w route_links i odświeżyć tile_graph. Sprawdzić oczekiwania testu SW, powtórzyć GIS oraz szwy z kompletem GLB. Import Unity, PHONE_RUN, Win64, VQA High clear/overcast przed i po oraz przejazd w obu kierunkach z rondami w 02 czekają na lidera. Brak bazowej sceny 01 w tym worktree.
