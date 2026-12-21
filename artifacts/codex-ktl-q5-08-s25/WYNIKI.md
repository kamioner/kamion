# Q5-08 S25 — odbiór otwarty

Gałąź codex-ktl-q5-08-s25, baza bcf9719c7c bez KtlRoot. Zmiany C# wyłącznie w łatkach na lokalnej kopii. Wersja podstawowa zmienia WorldStreamer, KtlRoot, ContactStrip, KtlSurfaces, KtlPoints, KtlReview, KtlFactoryTests i KtlFactoryPlayTests. Wariant łączony zmienia też KtlCover. Bez zmian danych, archiwum, scen i ustawień.

## Wynik

Wspólny licznik obejmuje MoveNext wszystkich kafli, przekazanie root, aktywację i wycofanie KTL na głównym wątku streamera. Praca cykliczna po kaflach. NMT w iteratorze 256 → 64 bloki na pas, 4 → 16 pasów (WORKING_VALUE), synchroniczny zachowuje 4. Jobs budynków, BakeMesh dla NMT, ścian, skrzyżowań i pasa kontaktu. Aktywacja po jednym dziecku, sprawdzenie colliderów i SyncTransforms przed Ready. Anulowanie sprząta również nieaktywny root. Limit jest kooperacyjny. Pojedyncze wywołania Unity, parsowanie GRF1, budowa instancji, upload, SyncTransforms i Complete przy anulowaniu mogą przekroczyć 4 ms. Odroczone niszczenie przez silnik widać dopiero w czasie całej klatki.

Wzorzec codex-ktl-odbior-unity-s25/retest/final/drive. Odtworzenie postoju z frames.csv od dystansu 0, krok 8 m gdy dystans < next*2048-1104 lub Ready, inaczej sumowanie ms. Kamera przyspieszona, bez pomiaru fizycznej ciężarówki.

| Miara | Przed | Po |
|---|---:|---:|
| Klatki / max ms / >100 ms całej klatki | 2431 / 991,5346 / 6 | UNVERIFIED |
| Maksimum fabryki synchronicznej ms | 985,299 | UNVERIFIED |
| Maksimum sumy publikacji ms / klatki publikacji >100 ms | UNVERIFIED | UNVERIFIED |
| Ready / unload | 6 / 5 | UNVERIFIED |
| Postój klatki / ms | 894 / 3953,2848 | UNVERIFIED |
| Od żądania do Ready | UNVERIFIED | UNVERIFIED |

## Dowody D107

Roslyn 10.0.404 na kopii, compile.ps1 z 36d11241af, warianty player/editor i oba assembly testów OK (compile.log, combined.log). Ostrzeżenia CS0649 w WorldAtmosphere. Ponowne zastosowanie obu łatek na świeżej kopii dało diff 0 z pominięciem końcowych białych znaków. GIS 77/77 w budgets.log.

pwsh artifacts/codex-ktl-q5-08-s25/offline.ps1 artifacts/check08
Próba .NET wycina z kopii źródeł Prepared do Node, KtlFrame i SeamReady, używa KtlCatalog, KtlReader i MiniJson. Zastępuje Lerp i RoundToInt odpowiednikami .NET. Sześć plików z F:/kamion-archiwum/ktl-podlasie, 092-092 do 092-087, 251280–721008 próbek wejściowych siatki. 6 anulowań i 6 uszkodzeń odrzuconych, szew zamknięty w Activating, zegar syntetyczny 2+2 ms. offline.log i combined-offline.log. Nie wykonuje Jobs, profili, renderu ani PhysX. Wynik w grze, brak wycieku i wjazd przed kolizją pozostają UNVERIFIED.

## Integracja lidera

Na bazie a5c8a64a03 z fabryką 36d11241af i pasami NMT zastosować raz streamer.patch, factory.patch i review.patch z Q5-04 (5a4e449592). Następnie z katalogu repozytorium po udostępnieniu dowodów

    $a='artifacts/codex-ktl-q5-08-s25'
    git apply --check "$a/publication.patch"
    git apply "$a/publication.patch"

Wariant łączony wymaga dodania KtlCover.cs z 88293eb77f wraz z jego .meta. Zachować zmiany pakowania zasobów Q5-05 osobno. Nie nadpisywać streamera i fabryki starszymi wersjami. cover-profiles.patch zawiera dostosowane profiles.patch z Q5-06, które osobno koliduje z porcjowaniem w KtlSurfaces.

    git apply --check "$a/cover-profiles.patch"
    git apply "$a/cover-profiles.patch"

Q5-07 cb766fa0ad zmienia dane brzegu. Lider musi uzgodnić jeden manifest wejściowy z profilami Q5-06 i brzegiem Q5-07, potwierdzić zgodność profili z NMT. Tej kombinacji danych nie sprawdzono.

## Q5-19

Uruchomić EditMode i PlayMode z KTL_INPUT, sprawdzić brak pominięć. W Win64 D3D11 High 1280×720 powtórzyć DW678 → 092-087 przez KtlReview -drive na tych samych danych. gate.txt wymaga max ≤4 ms (WORKING_VALUE), zera >100 ms, 6 Ready, 5 unload i końca na kaflu 6. Porównać publication.csv, ready.csv, frames.csv, builds.csv i stream.txt, w tym stopped_frames i wait_ms. Sprawdzić unload.csv oraz kontakt osi. Przed i po clear/overcast według final/photos/cameras.txt i seams, bez zmiany FOV, pozycji i celu. Obejrzeć PNG. Unity, build_world, player i render pominięte zgodnie z kartą. Bez odbioru do wyniku Q5-19.
