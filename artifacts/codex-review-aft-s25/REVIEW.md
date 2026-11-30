# Przegląd scaleń z 30 listopada 2026

Punkt odniesienia to `main` na `bad276307`. Historia pierwszego rodzica od 10:00 obejmuje 18 scaleń. Poniższe wyniki dotyczą wskazanych zmian wykonawczych, planów i ADR. Priorytety opisują wpływ na najbliższe użycie danej funkcji.

## P1 · Eksport trasy zatrzyma się dla 44 nowych kafli

`Data/Regions/dw678-01/route_endpoints.json:2` jest pierwszym przykładem niezgodności z `scripts/export-route.py:91`. Po wyliczeniu przejazdu eksporter odczytuje `route["description"]`, zanim zapisze `route_start.json`. Pole pominięto we wszystkich 13 nowych plikach DW678, 23 DK65 i 8 DW676. Wszystkie 14 plików etapu 1 je zawiera. Na czystym imporcie nie powstanie trasa startowa, a przy ponowieniu stary plik pozostanie na dysku.

Reprodukcja bez generacji świata, z katalogu worktree w PowerShellu:

```powershell
'from pathlib import Path; import json; print(json.loads(Path("Data/Regions/dw678-01/route_endpoints.json").read_text(encoding="utf8"))["description"])' | cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -
```

Wynik to `KeyError: 'description'`. Plik `reprodukcja.txt` zawiera wynik wyrażenia pobranego bezpośrednio z AST eksportera dla czterech przykładowych kafli. Liczności wszystkich definicji zawiera `pomiar.txt`.

## P2 · Jawny import bez manifestu zgłasza sukces procesu

`game/Assets/_Project/Editor/Audio/VehicleAudioImporter.cs:45` oraz `scripts/build-lab.ps1:36`. Kiedy brakuje lokalnego `art-source/audio/generated/manifest.json`, metoda Import zwraca false. ImportBatch loguje NO_MANIFEST i wychodzi z kodem 0. Skrypt akceptuje każdą linię AUDIOIMPORT_RESULT przy kodzie 0. Automatyzacja może więc potwierdzić regenerację mimo pominięcia wszystkich klipów. To zachowanie istniało przed scaleniem audio.

Reprodukcja dla lidera w checkoucie bez manifestu, z dostępnymi zasobami placu: uruchomić `pwsh scripts/build-lab.ps1 -BuildTarget Win64` i porównać kod procesu z wpisem NO_MANIFEST. W review sprawdzono przepływ sterowania. Z prawidłowym manifestem zarówno ImportBatch, jak i pozycja menu nadal prowadzą do Import. Windows i Android wywołują RequireLibraryForBuild (BuildCommands.cs, linie 77 i 180), który ładuje śledzony bank i osobno uruchamia obsługę GPS.

## P2 · Jawny import może pominąć zmienione próbki WAV

`game/Assets/_Project/Editor/Audio/VehicleAudioImporter.cs:82`. Jeżeli źródło i cel mają tyle samo bajtów, a data źródła jest wcześniejsza lub identyczna, importer pozostawia cel. Ponowny import banku może więc zakończyć się OK ze starym dźwiękiem. Warunek kopiowania poprzedza scalenie.

Reprodukcja dla lidera na kopii: przygotować dwa WAV o tej samej długości i różnych próbkach, nadać im ten sam LastWriteTimeUtc, wskazać źródło w manifeście i uruchomić ImportBatch. Porównać SHA-256 źródła i celu. Wynik wynika z warunku kopiowania, odsłuch i przebieg w Unity pozostają UNVERIFIED.

## P3 · Opcja diagnostyczna --derive nie obsługuje nowych definicji

`tools/worldgen/regions.py:1094`. Wszystkie 58 nowych regionów wskazuje jeden z pięciu identyfikatorów nieobecnych w analyze_candidates.CANDIDATES. Po załadowaniu OSM wywołanie `regions.py --derive dw676-suprasl-01` kończy wyszukiwanie przez next() wyjątkiem StopIteration. Reprodukcja statyczna podstawiła puste wejście OSM i wynik budowy grafu, a następnie wykonała rzeczywistą metodę route_for na rzeczywistym rejestrze. Wynik jest w `reprodukcja.txt`. Dotyczy to diagnostyki bbox, zwykły eksport korzysta z osobnego pliku punktów trasy.

## Pozostałe sprawdzenia

- Zbiór d67-full miał 54 wpisy przed planami i 54 po scaleniu. Bieżący load_tiles zwrócił 54 kafle. Przecięcie każdego z tych zbiorów z 58 nowymi definicjami jest puste. Wszystkie nowe identyfikatory są w REGIONS. Testy obu ręcznie połączonych bloków sprawdziły także geometrię i sąsiedztwa. Zestaw etapu 2 odwołuje się dodatkowo do jednego kafla etapu 1.
- Izolacja grafu nie oznacza identycznego tła po regeneracji. Zgodnie z regułą w `tools/worldgen/streetscape/far_field.py:597` już wpis w REGIONS rezerwuje bbox i wyklucza stamtąd budynki dalekiego planu. Skalę wpływu wizualnego pozostawiono UNVERIFIED.
- Scalenie seam-knyszynska2 zmienia wyłącznie ADR 0292. Sprawdzony graf Porosłów ma nadal 691 krawędzi. Liczba 693 w ADR pochodzi z odtworzenia w pamięci przez autora. Odbiór szwu w buildzie pozostaje otwarty.
- Reimport przeszedł test PowerShell na syntetycznych katalogach. Atrybut Git specyfikacji wiaduktu wymusza LF. Testy obejmowały paved, most, cztery wskazane pliki budżetowe, opcje eksportera, metryki obrazów, graf kafli, zestawy etapów oraz kontrakt buildu audio. Łącznie 192 testy pytest przeszły. Szczegóły w `pytest.txt` i `reimport.txt`.
- `tools/docs/adr_index.py --check` potwierdził aktualność indeksu. Audyt zgłasza też odwołania do 0216b, podczas gdy śledzony dokument nosi numer 0216.
