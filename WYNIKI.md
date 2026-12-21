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
