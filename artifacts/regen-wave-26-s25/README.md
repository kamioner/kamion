# Fala 26 · S8 Jeżewo – Zambrów

Wejście to [etap 8](../../Data/Plans/d67-etap8/PLAN.md). Zależność techniczna to odebrany `s8-12` z etapu 1, z pełnymi GLB High/Low i wejściem od `s8-11`. Zgodnie z kolejnością właściciela `prepare` wymaga również katalogu odebranego etapu 7. Osobny worktree na gałęzi `regen-wave-26-s25` z junctionami `Data/raw/derived` i `Data/raw/gugik`.

## Bramki

1. `pwsh artifacts/regen-wave-26-s25/prepare.ps1`. Wspólna blokada `artifacts/locks/regional-waves.lock`, odczyt danych offline, weryfikacja SHA, NoData kotwicy i High clear/overcast przed zmianą.
2. `pwsh artifacts/regen-wave-26-s25/chain.ps1`. Grafy oraz wysokości, kontrola masek i zakazów względem PBF, konteksty szwów przed GLB, kontrola ścieżek, KRTG/KNAV, import Low i High. Runtime zajmuje slot heavy dla etapów wymagających Unity lub generatora świata. Uruchamiać polecenia na pierwszym planie.
3. Po eksporcie grafów dopasować [szkic linków](../../Data/Plans/d67-etap8/route_links.WORKING_VALUE.yaml) do końców pasów. Zachować po jednym `paths` na wizytę. Scalić listy `links` i `corridors` do `Data/Streaming/route_links.yaml` przed `final`. Sprawdzić dojazd od `s8-11` do Zambrowa i jezdnię powrotną osobno. Na powrocie test zaczyna się od linku przy Zambrowie na właściwej jezdni. Domyślna trasa samodzielna tego kafla biegnie w stronę Zambrowa, dlatego na powrót potrzebny jest start na właściwym pasie podczas przejazdu QA.
4. `pwsh artifacts/regen-wave-26-s25/final.ps1`. Oba kierunki, graf, rzędne i spójność szwów, cztery bramki budżetowe i test GIS planu. Losowy inny portal poza obszarem planowanej osi nie zalicza bramki.
5. Obejrzeć PNG High clear i overcast w katalogu `artifacts/regen-wave-26-s25/vqa` głównego repo. Porównać parę przed/po dla kotwicy i po imporcie z sąsiadami/bez dla nowych kafli. Zacząć od 16/17/18, 21/22, 09/10, 01/02 i wejścia z `s8-12`. Dorenderować wspólny widok trzech kafli narożnika z obu kierunków, jeśli standardowa kamera nie obejmuje pełnego pomostu. Sprawdzić regresję starego przejazdu przez Jeżewo. `final.ps1 -VisualAccepted` sprawdza aktualność odcisków kadrów i wyjść przed publikacją.
6. Jeśli pierwszy link przy Jeżewie odjeżdża od pasa, sprawdzić klamrę `head_from: route:s8-11`. Jeżeli pomost lub zapory nie przejdą odbioru, zmienić plan i wznowić od `prepare`.

`reimport.ps1 -Tile s8-zambrow-XX` ponawia import z odebranego świata. `check-corridors.py --links <route_links.json>` powtarza kontrolę etapu 8 bez Unity. `-WhatIf` sprawdza plan i polecenie bez przygotowania fali.
