# Odbiór szwów fali 19 · DW669 i S8 W

Gałąź `codex-w19-seams-s25`. Kod i odtworzony graf do commitu `9981db011`. Przebudowa i odbiór scen należą do worktree fali 19.

## Zmiana

- `roads/seam_taper.py` stosuje tę samą regułę po obu stronach szwu. Drugi przebieg `assign_sides` wykrywał przy sąsiedniej jezdni ograniczony odstęp (`tight`) w jednym kaflu, podczas gdy drugi wybierał wiejski pas dzielący. Planer wybiera teraz profil ograniczony dla obu końców. Dzięki temu opaska nie wchodzi na sąsiednią jezdnię.
- W Krywlanych wycofano filtr z ADR 0314, który usuwał dwie drogi na dawniej otwartej zachodniej krawędzi. `build_region.py` odtworzył graf offline w prywatnym katalogu. Zmieniono tylko graf i jego SHA256 w manifeście. Dwa lokalne cofnięcia zapór są zapisane w `world_edge.authored.json` jako `WORKING_VALUE`.
- Regresje znajdują się w `tests/gis/test_wave19_seams_s25.py`. Decyzje zapisano w ADR 0275 i 0314.

## Porównanie offline

Trzy badane szwy, 33 przecięcia dróg. Liczba FAIL spadła z **8 do 0**, a UWAGA z 1 do 0. Tabela pokazuje odległość krawędzi w metryce QA `hw + pobocze utwardzone`, liczoną od osi drogi.

| Szew | OSM i strona | Przed [m] | Po [m] | Profil po obu stronach |
| --- | --- | ---: | ---: | --- |
| s8-06 / s8-07 | w251431121 L | 6,750 / 7,250 | 6,750 / 6,750 | Krawężnik płaski |
| s8-06 / s8-07 | w536211828 P | 5,000 / 4,500 | 4,500 / 4,500 | Krawężnik |
| s8-10 / s8-11 | w536432121 P | 5,375 / 4,875 | 4,875 / 4,875 | Krawężnik |

Na szwie z DW669 way w251389617 ma dwa połączenia, a w271890047 jedno. Różnica osi wynosi 0,000 m w trzech porównaniach. Graf Krywlanych ma 396 zamiast 393 węzłów i 455 zamiast 452 krawędzi. Powtórzenie regeneracji potwierdziło identyczne SHA256 sześciu plików. W modelu zapór odstępy w dwóch dawnych konfliktach wynoszą 7,59 m (wcześniej 0,07 m) i 6,05 m (wcześniej 0,00 m). Audyt wykrył dwie inne pary przed `ResolveClosures` i obie zaklasyfikował jako możliwe do przecięcia przez importer. Import Unity pozostaje do weryfikacji.

**Pytest** zakończył się wynikiem 72/72. Siedem regresji i cztery wymagane pliki budżetowe (65 testów) przeszło. Wyniki budżetowe dotyczą obecnie zapisanych artefaktów.

[Raport przed](seams-before.md) · [Raport po](seams-after.md) · [Log pytest](pytest.log) · [Regeneracja grafu](build-region.log) · [Audyt zapór](edge-closures.log) · [Przekroje S8](s8-przekroje.png) · [Graf DW669](dw-graf.png)

Obejrzano 10 archiwalnych PNG High sprzed zmian (clear i overcast, pięć kafli fali 19) oraz dwa wykresy danych przed i po. Kadry trasowe sprzed zmian nie pozwalają ocenić wszystkich pięciu dróg w punkcie przecięcia. Bieżące worktree nie ma zaimportowanych scen, a pełna przebudowa zapisuje do wyłączonych ścieżek `Data/raw/derived` i `Data/Regions/*/generated`. Do odbioru pozostają przebudowa sześciu kafli, import, rzeczywiste kadry High po zmianie oraz końcowa bramka fali 19.

## Redo-one w worktree lidera

Po integracji zatwierdzonych zmian przebuduj kolejno `bialystok-krywlany`, `dw669-wiadukt`, `s8-06`, `s8-07`, `s8-10` i `s8-11`. Krywlany mają już odtworzony `roads.graph.json` i jego manifest. Ten blok odtwarza etap pojedynczego kafla dostępnymi funkcjami fali 19 i przechowuje dowody oddzielnie od oryginalnego pomiaru.

Przed integracją zachowaj dotychczasowe kadry fali 19. Dla Krywlanych użyj starej sceny w checkoutcie fali. Po wczytaniu `common.ps1` ustaw katalog dowodów jak poniżej i wykonaj `Render-Tile 'bialystok-krywlany' before`. Jeśli sceny brakuje, przed integracją użyj `Import-Tile 'bialystok-krywlany'` z dotychczasowym grafem i GLB. Obie pogody powinny używać tych samych kamer. Po imporcie obejrzyj te same PNG oraz sprawdź zachodnią krawędź Krywlanych z DW669 wczytanym i wyłączonym.

```powershell
. ./artifacts/regen-wave-19-s25/common.ps1
Initialize-WaveRuntime
$evidenceDir = Join-Path $mainRoot 'artifacts/codex-w19-seams-s25'
$env:KAMION_ARTIFACTS_DIR = $evidenceDir
$env:KAMION_OFFLINE = '1'
New-Item -ItemType Directory -Force "$evidenceDir/logs" | Out-Null
$redoTiles = 'bialystok-krywlany','dw669-wiadukt','s8-06','s8-07','s8-10','s8-11'
$waveLock = Enter-WaveLock 'chain'
try {
    foreach ($id in $redoTiles) {
        $redoLog = "$evidenceDir/logs/redo-$id.log"
        Invoke-WithHeavySlot $waveName $redoLog {
            Invoke-WaveStep 'check-route' $python @('tools/worldgen/roads/build_world.py','--region',$id,'--check-route') $redoLog
            Assert-TurnRestrictions $id
            Invoke-WaveBuild $id $waveName $redoLog
            Invoke-WaveStep 'far_field' $python @('tools/worldgen/streetscape/far_field.py','--region',$id) $redoLog
            Invoke-WaveStep 'export-route' $python @('scripts/export-route.py','--region',$id) $redoLog
            Invoke-WaveNavMap $id $redoLog
            Invoke-WaveFidelity $id $redoLog
        }
        Import-Tile $id
    }
} finally {
    $waveLock.Dispose()
}
foreach ($id in $redoTiles) { Render-Tile $id after }
$closureLog = "$evidenceDir/logs/vqa-krywlany-closures.log"
Invoke-WaveUnity $waveName $closureLog {
    foreach ($light in 'clear','overcast') {
        $dest = "$evidenceDir/vqa/after-krywlany-solo/$light"
        Invoke-WaveStep 'QA zapór Krywlanych' pwsh @('-File','scripts/visual-qa.ps1','-Scene','World_bialystok-krywlany_High','-Pc','-BuildTarget','Win64','-Tier','High','-Lighting',$light,'-Neighbours','none','-OutputDir',$dest) $closureLog
    }
}
pwsh -NoProfile -File artifacts/regen-wave-19-s25/final.ps1
```

Porównaj sześć przypadków pobocza w najnowszym raporcie szwów oraz odbierz oba istniejące połączenia dróg w Krywlanych. Przy imporcie Krywlanych sprawdź brak wyjątku `closure rows overlap after ResolveClosures`. Audyt Pythona korzysta z uproszczonego modelu zapór i nie zastępuje importu.
