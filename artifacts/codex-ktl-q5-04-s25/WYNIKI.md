# Q5-04 S25 — odbiór wydajności otwarty

Gałąź codex-ktl-q5-04-s25, baza faf45cbf6a. W WorldStreamer.cs przeniesiono wywołanie fabryki przed OnKtlReady. Iterator pozostaje w Loading, zwalnia się przy zmianie stanu, unload i zamknięciu. Po walidacji następuje Activating i istniejąca bramka Ready. Bez rejestracji iteratora działa stara fabryka synchroniczna.

## Integracja przez lidera

W bazie zadania brakuje KtlRoot.cs i KtlReview.cs. Nie scalano gałęzi. Dla odbioru z fabryką 36d11241af i pasami NMT przygotowano komplet łatek względem a5c8a64a03. Po integracji tej wersji wziąć pliki z katalogu dowodów. Zastosować streamer.patch zamiast przenoszenia zmiany WorldStreamer.cs z 6eed2f16d6 drugi raz.

    $q='artifacts/codex-ktl-q5-04-s25'
    git apply --check "$q/streamer.patch" "$q/factory.patch" "$q/review.patch"
    git apply "$q/streamer.patch" "$q/factory.patch" "$q/review.patch"

factory.patch dekoduje sekcje i przygotowuje próbki EPSG:2180 na workerze. Cztery pasy po 256 bloków zachowują siatkę odbioru. TerrainJobs i Physics.BakeMesh pracują jako Jobs. Iterator sprawdza zakończenie, publikuje na głównym wątku i sprząta po anulowaniu. Przy anulowaniu Complete może czekać na aktualny job. Drogi z pasem kontaktu, budynki i punkty pozostają osobnymi synchronicznymi etapami. Ich maksima wymagają pomiaru.

## Pomiary

Dane wejściowe z artifacts/codex-ktl-odbior-unity-s25/retest/final/drive, frames.csv, builds.csv, player.log i stream.txt. GTX 1070, High, dw678-11 do 092-087, przyspieszona kamera. 6 Ready, 5 unload, 3 rebazy. Percentyle nearest rank.

|Metryka|Przed|Po|
|---|---:|---|
|Klatki / ponad 100 ms|2431 / 6|UNVERIFIED|
|p50 / p95 / p99 ms|0,8311 / 1,3859 / 2,0424|UNVERIFIED|
|p99,9 / max ms|685,408 / 991,5346|UNVERIFIED|
|Fabryka p50 / max ms|676,779 / 985,299|UNVERIFIED|
|Pamięć Unity p50 / max B|235869870 / 336578931|UNVERIFIED|
|GC B na klatkę|UNVERIFIED|UNVERIFIED|

77/77 GIS w budgets.log. Roslyn player i editor na gałęzi w branch.log oraz na czystej kopii runtime a5c8a64a03 z łatkami w compile.log. Kompilacja offline wg compile.ps1 z 36d11241af. Brak wygenerowanych scen World_dw678-11_High i World_knyszyn-w_High w worktree, brak Probe.exe w udostępnionych dowodach. Nie uruchomiono Unity, playera ani visual-qa. Brak potwierdzenia anulowania, kontaktu i PNG po zmianach.

## Powtórzenie odbioru

Po integracji i przygotowaniu scen uruchomić TileLab.LabBuild.Review z blokadą PHONE_RUN i slotem heavy. W tym samym Probe.exe wykonać dwa przejazdy z osobnymi katalogami wyjściowymi i osobno powtórzyć oba z -seams dla zdjęć High clear/overcast i unload.csv. Przykład argumentów dla wariantu synchronicznego, w drugim pominąć -syncKtl.

    -force-d3d11 -ktl 1 -ktlDir F:\kamion-archiwum\ktl-podlasie -drive -syncKtl -review <istniejący_katalog> -logFile <katalog>\player.log
    scripts/cli-jobs/wgpy.cmd artifacts/codex-ktl-q5-04-s25/metrics.py <katalog>

W A/B tryb synchroniczny wykonuje te same etapy bez oddawania klatki. factory_ms sumuje czas głównego wątku, peak_step_ms mierzy najdłuższy krok, elapsed_ms obejmuje oczekiwanie. gc_bytes=-1 oznacza niedostępny licznik. allocated_bytes mierzy stan pamięci Unity. W unload.csv sprawdzić pięć unikalnych usuniętych kafli, MISS nad starym środkiem i ID aktywnego kafla nad jego środkiem. To próba terenu, kontakt kół na drodze wymaga dodatkowego odbioru.
