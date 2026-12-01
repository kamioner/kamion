# Fala 20 · DW678 od Krywlan do Łupianki Starej

Po odbiorze fali 19 zintegruj jej wpisy katalogu, grafy i trasy. Współdzielony `derived` musi zawierać GLB zgodne z manifestami Krywlan i `dw669-wiadukt`. [Inwentarz etapu 2](../../Data/Plans/d67-etap2/cache.csv) zawiera przypięcia lokalnych arkuszy wymagane już przez `prepare`.

```powershell
$w = './artifacts/regen-wave-20-s25'
& "$w/prepare.ps1" -Wave19Accepted -WhatIf
& "$w/chain.ps1" -WhatIf
& "$w/reimport.ps1" -Tile dw678-01 -WhatIf
& "$w/final.ps1" -WhatIf
& "$w/final.ps1" -VisualAccepted -WhatIf
```

[Wspólna procedura wykonania i odbioru](#wykonanie-fal-2024). Na 14 szwach sprawdź właściwe jezdnie i łącznice obu kierunków. Zachowaj przejazd DW669 na Wiadukcie. Dla DW678 sprawdź przejazd między granicą wschodnią i południową oraz powrót, aż do mety w `dw678-13`.

## Wykonanie fal 20–24

Kolejność zależności to **19 → 20 → 21 → 24**. Fale **22 i 23** mają kotwice z wcześniejszej sieci i niezależne kolejki. Można je odbierać przed falą 24 lub po niej. Uruchamiaj po jednej fali, na jej gałęzi wykonawczej. Scalanie wykonuje lider. Przy każdej integracji przenieś śledzone grafy, trasy, manifesty i katalog, zachowując zgodne GLB we współdzielonym `derived`.

1. Wykonaj `prepare` ze wskazanym przełącznikiem, bez `-WhatIf`. Bramka sprawdza zintegrowane etapy, przypięcia GUGiK i OSM, zasięg PRG dla rdzenia oraz pierścienia i lokalne CC0. Kotwice muszą mieć komplet obu wariantów GLB, SHA zgodne z manifestem i gotową trasę. `prepare` zapisuje bazowe PNG kotwic w High clear i overcast oraz wiąże je z grafem, trasą i manifestem użytym przy imporcie.
2. Wykonaj `chain` na pierwszym planie. Przed zapisem danych kolejka zapisuje kadry istniejących scen. Dla nowego kafla bez starszej sceny rejestruje `absent` w `run/tiles/<id>.before`. Następnie odtwarza indeksy, generuje grafy, wysokości i kontekst szwów dla fazy, sprawdza NoData i relacje OSM, buduje siatki po obu stronach szwów, eksportuje trasę kontrolną i KRTG/KNAV oraz importuje Low+High. Odciski uwzględniają także dane sąsiadów, z których generator odtwarza przekrój szwu. Do regeneracji po zmianie `authored_overrides` użyj ponownie `chain`. Polecenie `reimport -Tile` służy do ponownego importu aktualnego świata, w tym przebudowanych kotwic.
3. Na gotowych grafach i siatkach przejedź oba kierunki i uzupełnij `Data/Streaming/route_links.yaml`. Korytarz może wskazać `paths` równoległe do `tiles`, po jednej wartości `route` lub `link:<id>` na wizytę. Użyj tego pola, gdy kafel występuje ponownie albo ma kilka przejazdów. Oś z planu jest punktem odniesienia, a oba końce pasa muszą leżeć na tym samym szwie. Tolerancja 8 m od osi planu to `WORKING_VALUE`. Przejrzyj wysokości i geometrię w GLB, szczególnie przy zmianie rocznika NMT.
4. Wykonaj `final`. Przed renderem sprawdza korytarze swojej fali, wymaganych zależności oraz etapów już zintegrowanych w katalogu, raport szwów i cztery zestawy testów GIS. Obejrzyj PNG tych samych kamer w `before`, `after-none` i `after-neighbours` w High clear i overcast. Dla kafla ze statusem `absent` oceń obie wersje po imporcie i odnotuj brak porównania historycznego. Po odbiorze użyj `final -VisualAccepted`, który sprawdzi odciski dowodów i opublikuje katalog, graf i linki. Raporty i PNG trafiają do głównego `artifacts/regen-wave-XX-s25`. Po odbiorze wykonaj próbę playera z odpowiednim `Data/build_regions.d67-etap*.json`.

Przy wznowieniu kolejki uruchomionej starszym skryptem zachowaj pierwotne sceny i dowody. Jeśli istnieje znacznik generacji bez zapisanego pochodzenia bazy, kolejka zatrzyma się na wskazanym kaflu i wskaże potrzebę odzyskania jego wcześniejszej sceny i dowodów. Po przerwanym zapisie kotwicy ponów `chain`. Bazą pozostają zapisane wcześniej kadry.

Wspólna blokada serializuje operacje fal 20–24. Slot heavy obejmuje generatory i Unity. Zapas 40 GiB i szacunek co najmniej 2 GiB na większy zapis to `WORKING_VALUE`. Przy istniejących produktach skrypt powiększa szacunek zgodnie z ich rozmiarem. Zaplanuj osobne okno dla starszych kolejek korzystających z tych samych danych. Po każdym kroku dopisz wynik i następną komendę do `STATUS.md` oraz zatwierdź WIP.
