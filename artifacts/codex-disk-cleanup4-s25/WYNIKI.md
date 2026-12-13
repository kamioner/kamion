# Porządki C, D i E — codex-disk-cleanup4-s25

12.12.2026 • GB dziesiętne. Równoległe zadania tworzyły i usuwały katalogi. Zmiana wolnego miejsca obejmuje wszystkie procesy. Rozmiary usuniętych plików są logiczne, bez junctionów, bez korekty o twarde dowiązania.

|Dysk|Wolne przed GB|Wolne po GB|Zmiana GB|Usunięte w tym zadaniu B|
|---|---:|---:|---:|---:|
|C|30.594|111.233|+80.639|93868172354|
|D|98.943|98.943|+0.000|0|
|E|103.910|53.695|-50.215|32456187|

Najpierw D. Na początku i przy weryfikacji oba post12 miały exit=0, bez Library, poza main. Brak sierot. Trzeci katalog chroniony. Na E scalone worktree usuwano równolegle, żadnego nie przypisuję do mojego wyniku. Nie usuwałem gałęzi. Dla C sprawdziłem exit=0, kolejki, merge-base, czystość Git i plan rmwt. Po rmwt wykonano git worktree prune.

## Usunięte scalone worktree

|Katalog|Bajty|
|---|---:|
|repo\.claude\worktrees\codex-backlog-r312-s25|4973630380|
|repo\.claude\worktrees\codex-bialystok-integ2-s25|7524390112|
|repo\.claude\worktrees\codex-game-triage12-s25|4977984576|
|repo\.claude\worktrees\odbior-bialystok-bacieczki-dobrzyniewo-s25|13622819745|
|repo\.claude\worktrees\odbior-bialystok-bacieczki-lence-s25|14118924042|
|repo\.claude\worktrees\tile-bialystok-dojlidy-solniczki-s25|10088045345|
|repo\.claude\worktrees\tile-bialystok-piaski-s25|9593995575|
|repo\.claude\worktrees\tile-bialystok-starosielce-klepacze-s25|8602141432|

## Usunięte pozostałości bez rejestracji, gałęzi i .git

|Katalog|Bajty|
|---|---:|
|repo\.claude\worktrees\odbior-bialystok-dojlidy-stoczni-s25|7283299151|
|repo\.claude\worktrees\odbior-bialystok-zawady-zachod-s25|7659285260|
|repo\.claude\worktrees\tile-bialystok-bacieczki-polnoc-s25|5423656736|

Usunięto 56 katalogów __pycache__ i .pytest_cache w zakończonych zadaniach (katalog główny, tests, scripts, tools). uv cache prune po ponowieniu nie znalazł zbędnych wpisów. Brak cli-try*.log powyżej 50 MB w skanowanych artefaktach. Nie utworzono ZIP. Library usunięte wraz z katalogami nadrzędnymi są już w ich rozmiarach.

## Zakończone gałęzie poza main

Stan względem 5be798982. Status z ostatniej linii cli.status o nazwie gałęzi. Pominięto nazwy chronione. Sam exit nie oznacza akceptacji wyniku.

- codex-b092-s25 (exit=0, bez worktree)
- codex-b092fix-s25 (exit=0, bez worktree)
- codex-b103-s25 (exit=0, bez worktree)
- codex-b106-s25 (exit=0, bez worktree)
- codex-b113-s25 (exit=0, bez worktree)
- codex-b113fix-s25 (exit=0, bez worktree)
- codex-b116-s25 (exit=0, bez worktree)
- codex-b116fix-s25 (exit=0, bez worktree)
- codex-b131-s25 (exit=0, bez worktree)
- codex-b134-s25 (exit=0, bez worktree)
- codex-b135-s25 (exit=0, bez worktree)
- codex-b135fix-s25 (exit=0, bez worktree)
- codex-b136-s25 (exit=0, bez worktree)
- codex-b136fix-s25 (exit=0, bez worktree)
- codex-b137-s25 (exit=0, bez worktree)
- codex-b137fix-s25 (exit=0, bez worktree)
- codex-b138-s25 (exit=0, bez worktree)
- codex-b139-s25 (exit=0, bez worktree)
- codex-b141-s25 (exit=0, bez worktree)
- codex-b142-s25 (exit=0, bez worktree)
- codex-b144-s25 (exit=0, bez worktree)
- codex-b146-s25 (exit=0, bez worktree)
- codex-b147-s25 (exit=0, bez worktree)
- codex-b152-s25 (exit=0, bez worktree)
- codex-b153-s25 (exit=0, bez worktree)
- codex-b154-s25 (exit=0, bez worktree)
- codex-b155-s25 (exit=0, bez worktree)
- codex-b155fix-s25 (exit=0, bez worktree)
- codex-b156-s25 (exit=0, bez worktree)
- codex-b156fix-s25 (exit=0, bez worktree)
- codex-b157-s25 (exit=0, bez worktree)
- codex-b157fix-s25 (exit=0, bez worktree)
- codex-b158-s25 (exit=0, bez worktree)
- codex-b158fix-s25 (exit=0, bez worktree)
- codex-b162-s25 (exit=0, bez worktree)
- codex-b163-s25 (exit=0, bez worktree)
- codex-b165-s25 (exit=0, bez worktree)
- codex-b165fix-s25 (exit=0, bez worktree)
- codex-b167-s25 (exit=0, bez worktree)
- codex-b168-s25 (exit=0, bez worktree)
- codex-b169-s25 (exit=0, bez worktree)
- codex-b169fix-s25 (exit=0, bez worktree)
- codex-b170-s25 (exit=0, bez worktree)
- codex-b171-s25 (exit=0, bez worktree)
- codex-b171fix-s25 (exit=0, bez worktree)
- codex-b172-s25 (exit=0, bez worktree)
- codex-b173-s25 (exit=0, bez worktree)
- codex-b174-s25 (exit=0, bez worktree)
- codex-b175-s25 (exit=0, bez worktree)
- codex-b176-s25 (exit=0, bez worktree)
- codex-b177-s25 (exit=0, bez worktree)
- codex-b181-s25 (exit=0, bez worktree)
- codex-b186-s25 (exit=0, bez worktree)
- codex-b188-s25 (exit=0, bez worktree)
- codex-b189-s25 (exit=0, bez worktree)
- codex-b189fix-s25 (exit=0, bez worktree)
- codex-b190-s25 (exit=0, bez worktree)
- codex-b191-s25 (exit=0, bez worktree)
- codex-b192-s25 (exit=0, bez worktree)
- codex-b193-s25 (exit=0, bez worktree)
- codex-b194-s25 (exit=0, bez worktree)
- codex-b195-s25 (exit=0, bez worktree)
- codex-b195fix-s25 (exit=0, bez worktree)
- codex-b196-s25 (exit=0, bez worktree)
- codex-b197-s25 (exit=0, bez worktree)
- codex-b198-s25 (exit=0, bez worktree)
- codex-b199-s25 (exit=0, bez worktree)
- codex-b199fix-s25 (exit=0, bez worktree)
- codex-b200-s25 (exit=0, bez worktree)
- codex-b201-s25 (exit=0, bez worktree)
- codex-b206-s25 (exit=0, bez worktree)
- codex-b207-s25 (exit=0, bez worktree)
- codex-b208-s25 (exit=0, bez worktree)
- codex-b209-s25 (exit=0, bez worktree)
- codex-b210-s25 (exit=0, bez worktree)
- codex-b211-s25 (exit=0, bez worktree)
- codex-b212-s25 (exit=0, bez worktree)
- codex-b213-s25 (exit=0, bez worktree)
- codex-b229-s25 (exit=0, bez worktree)
- codex-b231-s25 (exit=0, bez worktree)
- codex-b234-s25 (exit=0, bez worktree)
- codex-b239-s25 (exit=0, bez worktree)
- codex-b240-s25 (exit=0, bez worktree)
- codex-b241-s25 (exit=0, bez worktree)
- codex-b243-s25 (exit=0, bez worktree)
- codex-b246-s25 (exit=0, bez worktree)
- codex-b247-s25 (exit=0, bez worktree)
- codex-b249-s25 (exit=0, bez worktree)
- codex-b250-s25 (exit=0, bez worktree)
- codex-b252-s25 (exit=0, bez worktree)
- codex-b254-s25 (exit=0, bez worktree)
- codex-b255-s25 (exit=0, bez worktree)
- codex-b256-s25 (exit=0, bez worktree)
- codex-b257-s25 (exit=0, bez worktree)
- codex-b258-s25 (exit=0, bez worktree)
- codex-b259-s25 (exit=0, bez worktree)
- codex-b260-s25 (exit=0, bez worktree)
- codex-b261-s25 (exit=0, bez worktree)
- codex-b262-s25 (exit=0, bez worktree)
- codex-b263-s25 (exit=0, bez worktree)
- codex-b264-s25 (exit=0, bez worktree)
- codex-b266-s25 (exit=0, bez worktree)
- codex-b267-s25 (exit=0, bez worktree)
- codex-b268-s25 (exit=0, bez worktree)
- codex-b269-s25 (exit=0, bez worktree)
- codex-b270-s25 (exit=0, bez worktree)
- codex-b271-s25 (exit=0, bez worktree)
- codex-b272-s25 (exit=0, bez worktree)
- codex-b455-s25 (exit=0, bez worktree)
- codex-b549-s25 (exit=0, bez worktree)
- codex-b551-s25 (exit=0, bez worktree)
- codex-b556-s25 (exit=0, bez worktree)
- codex-g11-polskie-nazwy-s25 (exit=0, E:)
- codex-g12-kopie-s25 (exit=0, E:)
- codex-g12-naciski-s25 (exit=0, E:)
- codex-g12-nadpisania-s25 (exit=0, E:)
- codex-g12-oktawa-s25 (exit=0, E:)
- codex-g12-przegub-s25 (exit=0, E:)
- codex-post12-integ-s25 (exit=0, bez worktree)
- codex-post12-integ2-s25 (exit=0, bez worktree)
- codex-post12-integ3-s25 (exit=0, D:)
- codex-post12-integ4-s25 (exit=0, D:)
- codex-szwy-bialystok-s25 (exit=0, E:)
- mistral-review-integration2-s25 (exit=0, bez worktree)
- mistral-review-w20-vqa-s25 (exit=0, bez worktree)

## Decyzje lidera

- Po ocenie wyników scalić wybrane gałęzie i ponowić kwalifikację. Dwa post12 na D zajmowały razem 9,511 GB.
- Zachowano tile-bialystok-dojlidy-stoczni-s25 na C (6 597 786 578 B). Zawiera prywatny Data/raw/derived/bialystok-dojlidy-stoczni bez odpowiednika w main. Najpierw zabezpieczyć kafel. Na E codex-g2-kalibracja-osi-s25 był na liście ochronnej.
- D:/kamion-archive i D:/kamion-backup tylko zmierzono. Sprawdzić politykę retencji przed dalszymi decyzjami.
- Bez Unity, visual-qa i testów GIS. Zmiany dotyczą wyłącznie porządków i raportu. STATUS.md lokalny poza commitem.

## Pomiar początkowy

Skan rozłożony w czasie, bez chronionych nazw, aliasów i własnego katalogu. Długie ścieżki C przeliczono z rozszerzonym prefiksem Windows. Rankingi według długości plików. Library pokazano osobno i nie należy ich dodawać do rozmiaru rodzica.

## Top 30 łącznie

|Katalog|Bajty|
|---|---:|
|repo\artifacts\regen-wave-20-s25|14523318211|
|E:\kamion-wt\tile-bialystok-antoniuk-s25|14222783486|
|repo\.claude\worktrees\odbior-bialystok-bacieczki-lence-s25|14118924042|
|repo\artifacts\regen-wave-19-s25|13879171996|
|repo\.claude\worktrees\odbior-bialystok-bacieczki-dobrzyniewo-s25|13622819745|
|repo\.claude\worktrees\codex-regen-generatory-s25|13604878738|
|repo\.claude\worktrees\tile-bialystok-dojlidy-gorne-s25|12681443190|
|repo\.claude\worktrees\odbior-bialystok-bagnowka-sowlany-s25|10150106730|
|repo\.claude\worktrees\tile-bialystok-dojlidy-solniczki-s25|10088045345|
|E:\kamion-wt\codex-bialystok-produkty-s25|9949346822|
|repo\.claude\worktrees\tile-bialystok-piaski-s25|9593995575|
|repo\.claude\worktrees\codex-unity-zielono-s25|9455854916|
|repo\.claude\worktrees\odbior-bialystok-dojlidy-izabelin-s25|8889743463|
|repo\.claude\worktrees\tile-bialystok-starosielce-klepacze-s25|8602141432|
|repo\.claude\worktrees\odbior-dw676-suprasl-02-s25|8346126313|
|repo\.claude\worktrees\odbior-bialystok-starosielce-zachod-s25|8184324206|
|repo\.claude\worktrees\odbior-bialystok-bagnowka-s25|8099427313|
|repo\.claude\worktrees\odbior-bialystok-pieczurki-grabowka-s25|7992718054|
|repo\.claude\worktrees\odbior-bialystok-krywlany-olmonty-s25|7780877158|
|repo\.claude\worktrees\odbior-dw676-suprasl-03-s25|7762639113|
|repo\.claude\worktrees\odbior-dw676-suprasl-01-s25|7743661266|
|repo\.claude\worktrees\odbior-bialystok-bacieczki-polnoc-s25|7673835520|
|repo\.claude\worktrees\odbior-bialystok-zawady-zachod-s25|7659285260|
|repo\.claude\worktrees\codex-bialystok-integ2-s25|7524390112|
|repo\.claude\worktrees\odbior-bialystok-dojlidy-stoczni-s25|7283299151|
|repo\.claude\worktrees\odbior-bialystok-dojlidy-zabludowska-s25|7128669364|
|repo\.claude\worktrees\odbior-bialystok-pieczurki-s25|6877060949|
|repo\.claude\worktrees\tile-bialystok-dojlidy-stoczni-s25|6597786578|
|repo\.claude\worktrees\odbior-bialystok-sienkiewicza-s25|6568185797|
|repo\.claude\worktrees\odbior-bialystok-bema-s25|6393220798|

## Top 30 artefaktów

|Katalog|Bajty|
|---|---:|
|repo\artifacts\regen-wave-20-s25|14523318211|
|repo\artifacts\regen-wave-19-s25|13879171996|
|repo\artifacts\codex-slope2-w669-s25|5830495486|
|repo\artifacts\regen-wave-14-s24|4201925233|
|repo\artifacts\drive-feel-s24|3486543423|
|repo\artifacts\codex-w19-seams-s25|2798496305|
|repo\artifacts\codex-gis-fix-s24|2461195814|
|repo\artifacts\patches2-s24|2090744830|
|repo\artifacts\vqa-wave5|1903314021|
|repo\artifacts\fields4-s24|1687873739|
|repo\artifacts\budget-w7-s24|1638993631|
|repo\artifacts\fields-s24|1483576783|
|repo\artifacts\s8-north-s24|1393570120|
|repo\artifacts\banks-verges-s24|1248827546|
|repo\artifacts\tile-bialystok-pieczurki-s25|1196130782|
|repo\artifacts\plaza-barn-fix-s24|1136364102|
|repo\artifacts\odbior-bialystok-dojlidy-kolonia-s25|1094390063|
|repo\artifacts\regen-wave-15-s25|1005138678|
|repo\artifacts\vegetation-r3|970987956|
|repo\artifacts\impostor-rebake-s24|919332808|
|repo\artifacts\klattow-s24|904681767|
|repo\artifacts\odbior-bialystok-zawady-zachod-s25|891055711|
|repo\artifacts\full-build-3-s24|870736887|
|repo\artifacts\road-surface-s24|852185885|
|repo\artifacts\full-build-4-s24|816253066|
|repo\artifacts\odbior-bialystok-dojlidy-stoczni-s25|813216793|
|repo\artifacts\hv-wires-s24|804663286|
|repo\artifacts\dk8-s8-s24|799120117|
|repo\artifacts\bialystok-bacieczki-polnoc|730802696|
|repo\artifacts\regen-wave-s24|718573892|

## Worktree D: do 30 pozycji

|Katalog|Bajty|
|---|---:|
|D:\kamion-wt\codex-post12-integ4-s25|4759104328|
|D:\kamion-wt\codex-post12-integ3-s25|4751441118|

## Worktree C: do 30 pozycji

|Katalog|Bajty|
|---|---:|
|repo\.claude\worktrees\odbior-bialystok-bacieczki-lence-s25|14118924042|
|repo\.claude\worktrees\odbior-bialystok-bacieczki-dobrzyniewo-s25|13622819745|
|repo\.claude\worktrees\codex-regen-generatory-s25|13604878738|
|repo\.claude\worktrees\tile-bialystok-dojlidy-gorne-s25|12681443190|
|repo\.claude\worktrees\odbior-bialystok-bagnowka-sowlany-s25|10150106730|
|repo\.claude\worktrees\tile-bialystok-dojlidy-solniczki-s25|10088045345|
|repo\.claude\worktrees\tile-bialystok-piaski-s25|9593995575|
|repo\.claude\worktrees\codex-unity-zielono-s25|9455854916|
|repo\.claude\worktrees\odbior-bialystok-dojlidy-izabelin-s25|8889743463|
|repo\.claude\worktrees\tile-bialystok-starosielce-klepacze-s25|8602141432|
|repo\.claude\worktrees\odbior-dw676-suprasl-02-s25|8346126313|
|repo\.claude\worktrees\odbior-bialystok-starosielce-zachod-s25|8184324206|
|repo\.claude\worktrees\odbior-bialystok-bagnowka-s25|8099427313|
|repo\.claude\worktrees\odbior-bialystok-pieczurki-grabowka-s25|7992718054|
|repo\.claude\worktrees\odbior-bialystok-krywlany-olmonty-s25|7780877158|
|repo\.claude\worktrees\odbior-dw676-suprasl-03-s25|7762639113|
|repo\.claude\worktrees\odbior-dw676-suprasl-01-s25|7743661266|
|repo\.claude\worktrees\odbior-bialystok-bacieczki-polnoc-s25|7673835520|
|repo\.claude\worktrees\odbior-bialystok-zawady-zachod-s25|7659285260|
|repo\.claude\worktrees\codex-bialystok-integ2-s25|7524390112|
|repo\.claude\worktrees\odbior-bialystok-dojlidy-stoczni-s25|7283299151|
|repo\.claude\worktrees\odbior-bialystok-dojlidy-zabludowska-s25|7128669364|
|repo\.claude\worktrees\odbior-bialystok-pieczurki-s25|6877060949|
|repo\.claude\worktrees\tile-bialystok-dojlidy-stoczni-s25|6597786578|
|repo\.claude\worktrees\odbior-bialystok-sienkiewicza-s25|6568185797|
|repo\.claude\worktrees\odbior-bialystok-bema-s25|6393220798|
|repo\.claude\worktrees\odbior-bialystok-skorupy-s25|5827400586|
|repo\.claude\worktrees\tile-bialystok-bacieczki-polnoc-s25|5423656736|
|repo\.claude\worktrees\codex-game-triage12-s25|4977984576|
|repo\.claude\worktrees\codex-backlog-r312-s25|4973630380|

## Worktree E: do 30 pozycji

|Katalog|Bajty|
|---|---:|
|E:\kamion-wt\tile-bialystok-antoniuk-s25|14222783486|
|E:\kamion-wt\codex-bialystok-produkty-s25|9949346822|
|E:\kamion-wt\odbior-bialystok-dojlidy-solniczki-s25|5890022315|
|E:\kamion-wt\codex-szwy-bialystok-s25|5126137566|
|E:\kamion-wt\codex-g10-kabina-s25|5014081831|
|E:\kamion-wt\codex-g12-cofanie-s25|5014058173|
|E:\kamion-wt\codex-b1008-s25|5007670755|
|E:\kamion-wt\codex-b1006-1009-s25|5007617636|
|E:\kamion-wt\codex-b1010-s25|5007505620|
|E:\kamion-wt\codex-g12-dowody-s25|5003334513|
|E:\kamion-wt\codex-g12-klosze-s25|5003161374|
|E:\kamion-wt\codex-g12-alokacje-s25|5003152895|
|E:\kamion-wt\codex-g11-testy-ci-s25|4979453583|
|E:\kamion-wt\codex-g11-zgodnosc-s25|4978377270|
|E:\kamion-wt\codex-g11-polskie-nazwy-s25|4954289115|
|E:\kamion-wt\codex-g10-powietrze-s25|4952213974|
|E:\kamion-wt\codex-g10-przejazd-s25|4949653671|
|E:\kamion-wt\codex-g10-przewoz-s25|4947865359|
|E:\kamion-wt\codex-g2-kalibracja-osi-s25|4346353610|

## game/Library wraz z kopiami zagnieżdżonymi

|Katalog|Bajty|
|---|---:|
|repo\.claude\worktrees\odbior-bialystok-zawady-zachod-s25\artifacts\odbior-bialystok-zawady-zachod-s25\lab\game\Library|3351511885|
|repo\.claude\worktrees\odbior-bialystok-dojlidy-stoczni-s25\artifacts\odbior-bialystok-dojlidy-stoczni-s25\run\game\Library|3303831368|
|repo\.claude\worktrees\odbior-bialystok-bacieczki-lence-s25\artifacts\odbior-bialystok-bacieczki-lence-s25\lab\game\Library|3302720173|
|repo\.claude\worktrees\odbior-bialystok-bacieczki-dobrzyniewo-s25\artifacts\odbior-bialystok-bacieczki-dobrzyniewo-s25\run\game\Library|3185948130|
|repo\.claude\worktrees\codex-unity-zielono-s25\game\Library|2941742900|
|repo\.claude\worktrees\codex-bialystok-integ2-s25\game\Library|2589582142|
|E:\kamion-wt\codex-g2-kalibracja-osi-s25\game\Library|2225117858|

## Tylko pomiar D

|Katalog|Bajty|
|---|---:|
|D:\kamion-backup|92643203977|
|D:\kamion-archive|32161422455|

## Usunięte cache Python

|Katalog|Bajty|
|---|---:|
|E:\kamion-wt\codex-g11-polskie-nazwy-s25\tests\dist\__pycache__|412757|
|E:\kamion-wt\codex-g11-polskie-nazwy-s25\tests\gis\__pycache__|430923|
|E:\kamion-wt\codex-g11-polskie-nazwy-s25\scripts\__pycache__|114079|
|E:\kamion-wt\codex-g11-polskie-nazwy-s25\tools\worldgen\navgraph\__pycache__|88219|
|E:\kamion-wt\codex-g11-polskie-nazwy-s25\tools\worldgen\qa\__pycache__|18085|
|E:\kamion-wt\codex-g11-polskie-nazwy-s25\tools\worldgen\roads\__pycache__|1099809|
|E:\kamion-wt\codex-g11-polskie-nazwy-s25\tools\worldgen\streetscape\__pycache__|2690207|
|E:\kamion-wt\codex-g11-polskie-nazwy-s25\tools\worldgen\terrain_mesh\__pycache__|67316|
|E:\kamion-wt\codex-g11-polskie-nazwy-s25\tools\worldgen\__pycache__|28482|
|E:\kamion-wt\codex-g11-polskie-nazwy-s25\.pytest_cache|22017|
|E:\kamion-wt\codex-g12-kopie-s25\tests\gis\__pycache__|431824|
|E:\kamion-wt\codex-g12-kopie-s25\tools\worldgen\qa\__pycache__|18077|
|E:\kamion-wt\codex-g12-kopie-s25\tools\worldgen\roads\__pycache__|1099657|
|E:\kamion-wt\codex-g12-kopie-s25\tools\worldgen\streetscape\__pycache__|2689895|
|E:\kamion-wt\codex-g12-kopie-s25\tools\worldgen\terrain_mesh\__pycache__|67284|
|E:\kamion-wt\codex-g12-kopie-s25\tools\worldgen\__pycache__|28466|
|E:\kamion-wt\codex-g12-kopie-s25\.pytest_cache|7158|
|E:\kamion-wt\codex-g12-naciski-s25\tests\gis\__pycache__|431834|
|E:\kamion-wt\codex-g12-naciski-s25\tools\worldgen\qa\__pycache__|18079|
|E:\kamion-wt\codex-g12-naciski-s25\tools\worldgen\roads\__pycache__|1099695|
|E:\kamion-wt\codex-g12-naciski-s25\tools\worldgen\streetscape\__pycache__|2689973|
|E:\kamion-wt\codex-g12-naciski-s25\tools\worldgen\terrain_mesh\__pycache__|67292|
|E:\kamion-wt\codex-g12-naciski-s25\tools\worldgen\__pycache__|28470|
|E:\kamion-wt\codex-g12-naciski-s25\.pytest_cache|7158|
|E:\kamion-wt\codex-g12-nadpisania-s25\tests\gis\__pycache__|541270|
|E:\kamion-wt\codex-g12-nadpisania-s25\tools\worldgen\qa\__pycache__|18082|
|E:\kamion-wt\codex-g12-nadpisania-s25\tools\worldgen\roads\__pycache__|1099752|
|E:\kamion-wt\codex-g12-nadpisania-s25\tools\worldgen\streetscape\__pycache__|2759793|
|E:\kamion-wt\codex-g12-nadpisania-s25\tools\worldgen\terrain_mesh\__pycache__|67304|
|E:\kamion-wt\codex-g12-nadpisania-s25\tools\worldgen\__pycache__|28476|
|E:\kamion-wt\codex-g12-nadpisania-s25\.pytest_cache|8250|
|E:\kamion-wt\codex-g12-oktawa-s25\tests\gis\__pycache__|431829|
|E:\kamion-wt\codex-g12-oktawa-s25\tools\audio\.pytest_cache|2739|
|E:\kamion-wt\codex-g12-oktawa-s25\tools\audio\tests\__pycache__|9762|
|E:\kamion-wt\codex-g12-oktawa-s25\tools\audio\__pycache__|31155|
|E:\kamion-wt\codex-g12-oktawa-s25\tools\worldgen\qa\__pycache__|18078|
|E:\kamion-wt\codex-g12-oktawa-s25\tools\worldgen\roads\__pycache__|1099676|
|E:\kamion-wt\codex-g12-oktawa-s25\tools\worldgen\streetscape\__pycache__|2689934|
|E:\kamion-wt\codex-g12-oktawa-s25\tools\worldgen\terrain_mesh\__pycache__|67288|
|E:\kamion-wt\codex-g12-oktawa-s25\tools\worldgen\__pycache__|28468|
|E:\kamion-wt\codex-g12-oktawa-s25\.pytest_cache|7158|
|E:\kamion-wt\codex-g12-przegub-s25\tests\gis\__pycache__|431834|
|E:\kamion-wt\codex-g12-przegub-s25\tools\worldgen\qa\__pycache__|18079|
|E:\kamion-wt\codex-g12-przegub-s25\tools\worldgen\roads\__pycache__|1099695|
|E:\kamion-wt\codex-g12-przegub-s25\tools\worldgen\streetscape\__pycache__|2689973|
|E:\kamion-wt\codex-g12-przegub-s25\tools\worldgen\terrain_mesh\__pycache__|67292|
|E:\kamion-wt\codex-g12-przegub-s25\tools\worldgen\__pycache__|28470|
|E:\kamion-wt\codex-g12-przegub-s25\.pytest_cache|7158|
|E:\kamion-wt\codex-szwy-bialystok-s25\tests\gis\__pycache__|1127039|
|E:\kamion-wt\codex-szwy-bialystok-s25\tools\worldgen\qa\__pycache__|155264|
|E:\kamion-wt\codex-szwy-bialystok-s25\tools\worldgen\roads\__pycache__|1187947|
|E:\kamion-wt\codex-szwy-bialystok-s25\tools\worldgen\streaming\__pycache__|21293|
|E:\kamion-wt\codex-szwy-bialystok-s25\tools\worldgen\streetscape\__pycache__|2756878|
|E:\kamion-wt\codex-szwy-bialystok-s25\tools\worldgen\terrain_mesh\__pycache__|67304|
|E:\kamion-wt\codex-szwy-bialystok-s25\tools\worldgen\__pycache__|205954|
|E:\kamion-wt\codex-szwy-bialystok-s25\.pytest_cache|26237|
