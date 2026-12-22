# ADR 0546 · codex-ktl-q5-01-s25

Odbiór techniczny NMT w Unity 6000.3.28f1 EditMode Win64 High. Kod 0, 11/11 kontroli. Domyślna ścieżka scen zachowana. KTL wymaga opt-in w edytorze. KtlTerrain rejestruje fabrykę i skrót biblioteki z export_batch, rozpoznaje siatkę Podlasia i tworzy wspólny mesh dla renderera i fizyki. WorldStreamer sprawdza komponenty, aktywuje po Place i odrzuca wynik anulowanej fabryki. KtlAcceptance wywołuje etapy streamera przez refleksję z kontrolowanym sąsiadem startowym.

Prawdziwy podlaskie-055-095 z export_batch, 524022 B, 636669 B surowych sekcji. SHA256 zgodny z manifestem. Przed aktywacją 0 opublikowanych rootów KTL, po aktywacji 1 z 279010 wierzchołkami i 553922 trójkątami, po unload 0. Raycast w środku trafia. Sprawdzono anulowanie przed publikacją i w fabryce, zwolnienie mesh i materiału oraz odrzucenie pustej siatki collidera. Failed w ostatnim wpisie P1 to oczekiwana próba ujemna. 78 testów pytest PASS w czterech zestawach GIS i test_ktl2.

Ostatnia pojedyncza próba edytora dała 7,984 ms odczytu z walidacją i 350,771 ms publikacji w ProgressKtlLoads. Odczyt zmierzono osobno. Publikacja obejmuje ponowną walidację, dekodowanie NMT, teselację i collider na głównym wątku. To ryzyko przycięcia. Nie kwalifikować do jazdy bez przeniesienia pracy poza główny wątek i pomiarów playera.

Obejrzano PNG High clear i overcast. Bezpośredni root przed streamingiem i po Ready mają parami identyczne SHA256. Po korekcie ekspozycji widoczna płaskorzeźba terenu bez przesunięcia. Własna kamera i presety EnvironmentLighting w próbie batch, bez sceny GLB i bez visual-qa.ps1. Materiał diagnostyczny. Brak oceny docelowego wyglądu, budynków, dróg, punktów, kontaktu kół, przejazdu, PlayMode i buildu. Graf GRF1 w tym eksporcie ma tylko plan drogi. Sprawdzić parę sąsiadów z GLB i fizyką przed rozszerzeniem eksperymentu.

Dowody w artifacts/codex-ktl-odbior-unity-s25 oraz kopia w artifacts/codex-ktl-q5-01-s25. Unity wygenerowało 26 niezwiązanych .meta, pozostawiono je poza commitem. Powtórzenie z katalogu worktree w PowerShell po sprawdzeniu PHONE_RUN

~~~powershell
. ./scripts/env.ps1
$a = 'artifacts/codex-ktl-odbior-unity-s25'
$owner = 'codex-ktl-q5-01-s25'
pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner $owner
if ($LASTEXITCODE) { throw 'slot' }
try {
    uv run --project tools/worldgen --with lz4 python tools/worldgen/ktl/export_batch.py --tiles podlaskie-055-095 --out $a
    if ($LASTEXITCODE) { throw 'export' }
    Invoke-UnityBatch -LogFile "$pwd/$a/unity.log" -BuildTarget Win64 -Arguments @('-executeMethod','Game.World.Import.KtlAcceptance.Run')
} finally { pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner $owner }
~~~


# Q10-01 · codex-ktl-q10-01-s25

Kod dla 02–06 zamrożony na c4187a228c32eed212c5961b8f2ac7c7332dd55f. Baza audytu 384f102872, po Q9 f62c02ff14 (exit=0, odbiór NIE, gate.log) merge 46b37decf2. Wznowienie z c9dd7264a4, merge main a0e545c4df. Tylko lab. Wykaz plików w files.txt w artifacts/codex-ktl-q10-01-s25.

## Regresje

Offline NUnit z atrapami Unity i wycinkami metod produkcyjnych. red.txt ze stosami 9/40 → final.txt 40/40. Kontrole poprawnych danych i B-06c zielone również przed. Komenda pwsh tests/ktl/Q10FixOffline.ps1.

- B-01 Water ogranicza wiersze do 0..255. Asercja pola po przycięciu również przy 1024.04 i -1032 m.
- B-02 Forest sprawdza zbiór pozycji i unikalność po podłogowym wyznaczeniu początku obu osi.
- B-03 Cover porównuje brzegi rastra wokół -6, -1, 0, 6 po poprawie ilorazu i reszty.
- B-04 Q10FixAtlasGeneration sprawdza obie kolejności zwrotów i pusty cache generacji.
- B-05 katalog wymaga sha256, generator=2 i dodatnich całkowitych bytes. ProviderRejectsBeforeScheduling odrzuca znak plus, z i długości 63/65. BothHexCases przechodzi.
- B-06 ColliderLostAfterActivation sprawdza sąsiadów po Clear. NextTileOnlyWithinBudget sprawdza kontynuację i wyczerpanie budżetu. RetireInsideMoveNext chroni pojedyncze Dispose i nowy wniosek. Brak potwierdzonego wycieku.
- B-07 WithdrawBlockedWorker z sukcesem i wyjątkiem. Wcześniej timeout testu 5 s, teraz zwrot przed sygnałem. Bufory i czytniki zwalniane po pracy. Stary wynik nie trafia do publikacji.
- B-08 PublishTwice sprawdza pełne kanały i ponowne użycie z fallbackiem. Quad z samymi pozycjami nadal potrzebuje generowania UV. Nie przypisujemy utraty UV wszystkim poboczom.
- B-09 b09-red.txt → b09-green.txt, 10/10 par w git z unikalnymi GUID. Po imporcie powtórzyć scripts/cli-jobs/wgpy.cmd -m pytest -q tests/ktl/test_q10fix.py.
- Osobny commit Buildings bez zmian treści metody (split.txt). Roslyn offline przed i po, compile-before-split.txt i compile.txt, ostrzeżenia CS0649 w WorldAtmosphere. GIS przez wgpy.cmd budget_0221, typology_0238, world_v31, hero_bridge 77/77 oraz B-09 razem 78/78 (gis-final.txt). Dodatkowy test_ktl.py nie zebrany, brak lz4 (interop.txt).

## Odbiór

Bez nowych zasobów, sprawdzono docs/LICENSES.md. Istniejące dane KTL w skali świata w metrach, dotychczasowy katalog i provider labu, Mesh w runtime, bez zmian pakowania playera. Test atlasu korzysta z art-source/world/vegetation.

Rachunek różnicowy surowych kanałów dla N wierzchołków z pełnym Color32 przy jednej kopii CPU i GPU to 2 × 4N = 8N B. Normale 12N i UV 8N zastępują kanały generowane, odpada tymczasowe 8N B przy pełnych UV. Brak nowych tekstur i mipów. Dochodzą bytes w katalogu (4 B danych na wpis plus wyrównanie), referencje generacji, zadania oraz pozostające do zakończenia pracy bufory. Szczyt zależy od nakładania prac, pojemności i narzutu alokatora. Limit 4194304 B WORKING_VALUE i wspólne 4 ms na klatkę UNVERIFIED.

Q10-odbior ma uruchomić Q10Fix EditMode i PlayMode Q10FixJourney (wczytanie, aktywacja, wyjazd i powrót), sprawdzić po każdym wyładowaniu liveMeshes=0 i atlasDelta=0, zmierzyć CPU+GPU względem bazy oraz czas strumienia. To asercje, rzeczywiste liczniki UNVERIFIED. Sprawdzić import meta oraz PNG przed/po z kamer Q8 High clear i overcast przy tym samym FOV. Bez Unity, build_world i aktywacji na tej karcie.
